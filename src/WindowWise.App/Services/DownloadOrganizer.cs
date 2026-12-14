using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace WindowWise.Services;

public sealed record DownloadRule(Guid Id, string NameContains, string Destination, bool Enabled);

public sealed record DownloadFile(string Path, long Length, DateTime LastWriteTimeUtc)
{
    public string Name => System.IO.Path.GetFileName(Path);
    public DateTime Modified => LastWriteTimeUtc.ToLocalTime();
}

public readonly record struct DownloadMoveResult(int Moved, int Skipped);

public readonly record struct DownloadMoveProgress(int Processed, int Total, int Moved)
{
    public int Skipped => Processed - Moved;
}

public sealed partial class DownloadOrganizer : IDisposable
{
    private static readonly HashSet<string> TemporaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".crdownload", ".part", ".partial", ".download", ".tmp", ".filepart", ".opdownload"
    };
    private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;
    private readonly object _gate = new();
    private readonly string _rulesPath;
    private DownloadRule[] _rules = [];
    private Dictionary<string, DownloadFile?>? _observed;
    private List<MoveEntry> _lastMove = [];
    private PeriodicTimer? _timer;
    private volatile bool _disposed;

    /// <summary>Resolves the Downloads folder and loads saved rules, leaving automatic moves paused if the rules cannot be read.</summary>
    public DownloadOrganizer(string? folder = null, string? rulesPath = null)
    {
        Folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder ?? GetDownloadsFolder()));
        _rulesPath = rulesPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WindowWise", "download-rules.json");
        try
        {
            using FileStream stream = File.OpenRead(_rulesPath);
            _rules = (JsonSerializer.Deserialize<SavedRule[]>(stream) ?? []).Select(ReadSavedRule).ToArray();
            if (_rules.Select(rule => rule.Id).Distinct().Count() != _rules.Length)
                throw new InvalidDataException();
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidDataException)
        {
            _rules = [];
            RulesUnavailable = true;
        }
    }

    public string Folder { get; }
    public bool RulesUnavailable { get; }
    public event EventHandler<DownloadMoveProgress>? AutomaticMoveProgressChanged;

    /// <summary>Starts the background scans that check Downloads for files eligible to move.</summary>
    public void Start()
    {
        if (_disposed || _timer is not null)
            return;

        var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        _timer = timer;
        _ = Task.Run(async () =>
        {
            Scan();
            while (await timer.WaitForNextTickAsync())
                Scan();
        });
    }

    /// <summary>Stops scheduled scans and prevents the current scan from starting another move.</summary>
    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
    }

    /// <summary>Returns a copy of the saved rules in their matching order.</summary>
    public DownloadRule[] GetRules()
    {
        lock (_gate)
            return [.. _rules];
    }

    public bool CanUndo
    {
        get
        {
            lock (_gate)
                return _lastMove.Count > 0;
        }
    }

    /// <summary>Lists eligible files in the Downloads root, newest first.</summary>
    public DownloadFile[] ListFiles() => Directory.EnumerateFiles(Folder)
        .Select(ReadFile)
        .OfType<DownloadFile>()
        .OrderByDescending(file => file.LastWriteTimeUtc)
        .ThenBy(file => file.Name, PathComparer)
        .ToArray();

    /// <summary>Adds a rule or updates it without changing its position in the matching order.</summary>
    public void SaveRule(DownloadRule rule)
    {
        rule = NormalizeRule(rule);
        if (rule.NameContains.Length == 0)
            throw new ArgumentException("Enter part of the file name.", nameof(rule));
        if (rule.Enabled && !Directory.Exists(rule.Destination))
            throw new DirectoryNotFoundException("The destination folder is unavailable.");
        lock (_gate)
        {
            var updated = _rules.ToList();
            int index = updated.FindIndex(existing => existing.Id == rule.Id);
            if (index < 0)
                updated.Add(rule);
            else
                updated[index] = rule;
            SaveRules(updated.ToArray());
        }
    }

    /// <summary>Returns the existing files that match the selected rule for a one-time move.</summary>
    public DownloadFile[] PreviewRule(DownloadRule rule) => ListFiles().Where(file => Matches(rule, file)).ToArray();

    /// <summary>Removes the rule with the given ID and persists the updated list.</summary>
    public void DeleteRule(Guid id)
    {
        lock (_gate)
            SaveRules(_rules.Where(rule => rule.Id != id).ToArray());
    }

    /// <summary>Writes the rules before applying them and records existing files so the new rules only act on future arrivals.</summary>
    private void SaveRules(DownloadRule[] updated)
    {
        if (RulesUnavailable)
            throw new IOException("Download rules are unavailable.");

        // Existing files are eligible for manual organization only, including after editing a rule.
        Dictionary<string, DownloadFile?>? baseline = null;
        if (updated.Any(rule => rule.Enabled))
        {
            try
            {
                baseline = CreateBaseline();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Editing and disabling rules still works when Downloads is temporarily unavailable.
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_rulesPath))!);
        string temporaryPath = _rulesPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream stream = File.Create(temporaryPath))
                JsonSerializer.Serialize(stream, updated);
            File.Move(temporaryPath, _rulesPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
        _rules = updated;
        _observed = baseline;
    }

    /// <summary>Moves a batch, reports each completed attempt, and records successful moves for undo.</summary>
    public DownloadMoveResult MoveFiles(IReadOnlyList<DownloadFile> files, string destination,
        IProgress<DownloadMoveProgress>? progress = null)
    {
        destination = ValidateDestination(destination);
        if (!Directory.Exists(destination))
            throw new DirectoryNotFoundException("The destination folder is unavailable.");
        lock (_gate)
        {
            var moved = new List<MoveEntry>();
            int processed = 0;
            foreach (DownloadFile file in files)
            {
                if (PathComparer.Equals(Path.GetDirectoryName(file.Path), Folder) &&
                    TryMove(file, Path.Combine(destination, file.Name), out MoveEntry? move))
                    moved.Add(move!);
                progress?.Report(new DownloadMoveProgress(++processed, files.Count, moved.Count));
            }
            RememberMoves(moved);
            return new DownloadMoveResult(moved.Count, files.Count - moved.Count);
        }
    }

    /// <summary>Restores files from the latest move to Downloads and keeps failed restores available to retry.</summary>
    public DownloadMoveResult UndoLastMove()
    {
        lock (_gate)
        {
            int restored = 0;
            var skipped = new List<MoveEntry>();
            foreach (MoveEntry move in _lastMove)
            {
                if (!TryMove(move.Destination, move.Source, out _))
                {
                    skipped.Add(move);
                    continue;
                }

                // A restored file stays in Downloads until the user moves it again.
                if (_observed is not null)
                    _observed[move.Source] = null;
                restored++;
            }
            _lastMove = skipped;
            return new DownloadMoveResult(restored, skipped.Count);
        }
    }

    /// <summary>Checks new files across consecutive scans and applies the first active rule that matches a stable file.</summary>
    public void Scan()
    {
        lock (_gate)
        {
            if (_disposed || !_rules.Any(rule => rule.Enabled))
                return;

            DownloadFile[] files;
            try
            {
                if (_observed is null)
                {
                    _observed = CreateBaseline();
                    return;
                }
                files = ListFiles();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _observed = null;
                return;
            }

            var current = new Dictionary<string, DownloadFile?>(PathComparer);
            var pending = new List<(DownloadFile File, string Target)>();
            foreach (DownloadFile file in files)
            {
                if (_disposed)
                    break;

                if (!_observed.TryGetValue(file.Path, out DownloadFile? previous) || previous is not null && previous != file)
                {
                    current[file.Path] = file;
                    continue;
                }

                if (previous is null)
                {
                    current[file.Path] = null;
                    continue;
                }

                DownloadRule? rule = _rules.FirstOrDefault(rule => rule.Enabled && Matches(rule, file));
                if (rule is null)
                {
                    current[file.Path] = null;
                    continue;
                }

                if (!CanMove(file))
                {
                    current[file.Path] = file;
                    continue;
                }

                pending.Add((file, Path.Combine(rule.Destination, file.Name)));
            }

            var moved = new List<MoveEntry>();
            int processed = 0;
            int total = pending.Count;
            if (total > 0 && !_disposed)
                AutomaticMoveProgressChanged?.Invoke(this, new DownloadMoveProgress(0, total, 0));

            foreach (var (file, target) in pending)
            {
                if (_disposed)
                    break;

                if (!Directory.Exists(Path.GetDirectoryName(target)) || File.Exists(target) || Directory.Exists(target))
                    current[file.Path] = null;
                else if (TryMove(file, target, out MoveEntry? move))
                    moved.Add(move!);
                else
                    current[file.Path] = file;

                processed++;
                if (processed < total)
                    AutomaticMoveProgressChanged?.Invoke(this, new DownloadMoveProgress(processed, total, moved.Count));
            }
            _observed = current;
            RememberMoves(moved);
            if (total > 0 && processed == total)
                AutomaticMoveProgressChanged?.Invoke(this, new DownloadMoveProgress(processed, total, moved.Count));
        }
    }

    /// <summary>Marks files already in Downloads so a new or edited rule skips them.</summary>
    private Dictionary<string, DownloadFile?> CreateBaseline() =>
        Directory.EnumerateFiles(Folder).ToDictionary(path => path, _ => (DownloadFile?)null, PathComparer);

    /// <summary>Replaces the undo history when the operation successfully moves at least one file.</summary>
    private void RememberMoves(List<MoveEntry> moved)
    {
        if (moved.Count > 0)
            _lastMove = moved;
    }

    /// <summary>Matches part of the file name without using the extension or letter case.</summary>
    private static bool Matches(DownloadRule rule, DownloadFile file) => rule.NameContains.Length > 0 &&
        Path.GetFileNameWithoutExtension(file.Name).Contains(rule.NameContains, StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks that the file is unchanged and can be opened exclusively before attempting a move without overwriting.</summary>
    private static bool TryMove(DownloadFile file, string destination, out MoveEntry? move)
    {
        move = null;
        try
        {
            if (!CanMove(file))
                return false;

            File.Move(file.Path, destination, overwrite: false);
            if (File.Exists(file.Path))
                return false;

            if (ReadFile(destination) is { } movedFile)
                move = new MoveEntry(file.Path, movedFile);
            else
                move = new MoveEntry(file.Path, file with { Path = destination });
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Checks that the file is unchanged and is no longer held by a writer.</summary>
    private static bool CanMove(DownloadFile file)
    {
        try
        {
            if (ReadFile(file.Path) != file)
                return false;

            using FileStream stream = File.Open(file.Path, FileMode.Open, FileAccess.Read, FileShare.None);
            return ReadFile(file.Path) == file;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Captures a file's size and modification time for stability checks, skipping temporary and special files.</summary>
    private static DownloadFile? ReadFile(string path)
    {
        if (TemporaryExtensions.Contains(Path.GetExtension(path)))
            return null;

        var info = new FileInfo(path);
        if (!info.Exists || (info.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
            return null;

        try
        {
            return new DownloadFile(path, info.Length, info.LastWriteTimeUtc);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads a saved rule and pauses legacy extension filters until the user reviews the name condition.</summary>
    private DownloadRule ReadSavedRule(SavedRule saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        DownloadRule rule = NormalizeRule(new DownloadRule(saved.Id, saved.NameContains, saved.Destination, saved.Enabled));
        return rule with
        {
            Enabled = rule.Enabled && rule.NameContains.Length > 0 && string.IsNullOrWhiteSpace(saved.Extension)
        };
    }

    /// <summary>Trims the name condition and validates the rule ID and destination.</summary>
    private DownloadRule NormalizeRule(DownloadRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (rule.Id == Guid.Empty)
            throw new ArgumentException("Invalid download rule.");

        return rule with
        {
            NameContains = rule.NameContains?.Trim() ?? "",
            Destination = ValidateDestination(rule.Destination)
        };
    }

    /// <summary>Resolves an absolute destination path and rejects the Downloads root as a move target.</summary>
    private string ValidateDestination(string destination)
    {
        if (string.IsNullOrWhiteSpace(destination) || !Path.IsPathFullyQualified(destination))
            throw new ArgumentException("Select a destination folder.", nameof(destination));

        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        if (PathComparer.Equals(Folder, fullPath))
            throw new ArgumentException("Select a folder other than Downloads.", nameof(destination));
        return fullPath;
    }

    /// <summary>Resolves the Windows Downloads known folder, with a fallback to the user profile.</summary>
    private static string GetDownloadsFolder()
    {
        var downloadsId = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        if (SHGetKnownFolderPath(in downloadsId, 0, IntPtr.Zero, out IntPtr path) == 0)
        {
            try
            {
                if (Marshal.PtrToStringUni(path) is { Length: > 0 } folder)
                    return folder;
            }
            finally
            {
                Marshal.FreeCoTaskMem(path);
            }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    /// <summary>Requests the current path of a Windows known folder from the shell.</summary>
    [LibraryImport("shell32.dll")]
    private static partial int SHGetKnownFolderPath(in Guid folderId, uint flags, IntPtr token, out IntPtr path);

    private sealed record MoveEntry(string Source, DownloadFile Destination);
    private sealed record SavedRule(Guid Id, string NameContains, string Destination, bool Enabled, string? Extension = null);
}
