using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WindowWise.Localization;
using WindowWise.Services;

namespace WindowWise.Views;

public partial class DownloadManagerView : UserControl
{
    private readonly DownloadOrganizer _organizer;
    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private DownloadFile[] _files = [];
    private Guid? _editingRuleId;
    private string _destination = "";
    private bool _busy;
    private bool _refreshing;

    /// <summary>Initializes the downloads and rules panels and refreshes them while the page is open.</summary>
    public DownloadManagerView(DownloadOrganizer organizer)
    {
        _organizer = organizer;
        InitializeComponent();
        SourceFolderText.Text = organizer.Folder;
        SourceFolderText.ToolTip = organizer.Folder;
        AddRuleButton.IsEnabled = !organizer.RulesUnavailable;
        if (organizer.RulesUnavailable)
            UiText.SetText(Feedback, "Saved rules could not be read. Automatic moves are paused.");
        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
        Loaded += async (_, _) =>
        {
            await RefreshRulesAsync();
            if (!IsLoaded)
                return;

            _refreshTimer.Start();
            await RefreshAsync();
        };
        Unloaded += (_, _) => _refreshTimer.Stop();
    }

    /// <summary>Refreshes the file list and undo state while preserving the selection when possible.</summary>
    private async Task RefreshAsync()
    {
        if (_busy || _refreshing || !IsLoaded)
            return;

        _refreshing = true;
        try
        {
            var (files, canUndo) = await Task.Run(() => (_organizer.ListFiles(), _organizer.CanUndo));
            if (!IsLoaded)
                return;

            if (!_files.SequenceEqual(files))
            {
                var selectedPaths = FileList.SelectedItems.OfType<DownloadFile>()
                    .Select(file => file.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                _files = files;
                FileList.ItemsSource = files;
                foreach (DownloadFile file in files.Where(file => selectedPaths.Contains(file.Path)))
                    FileList.SelectedItems.Add(file);
            }

            UndoButton.IsEnabled = !_busy && canUndo;
            InboxStatus.Visibility = files.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (files.Length == 0)
                UiText.SetText(InboxStatus, "No unorganized files in Downloads.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            InboxStatus.Visibility = Visibility.Visible;
            UiText.SetText(InboxStatus, "Unable to read the Downloads folder.");
            FileList.ItemsSource = _files = [];
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Reloads the rules and restores the selected rule by ID when it still exists.</summary>
    private async Task RefreshRulesAsync(Guid? selected = null)
    {
        DownloadRule[] rules = await Task.Run(_organizer.GetRules);
        RuleList.ItemsSource = rules;
        RuleList.SelectedItem = rules.FirstOrDefault(rule => rule.Id == selected);
    }

    /// <summary>Enables the move action when at least one file is selected.</summary>
    private void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        MoveButton.IsEnabled = !_busy && FileList.SelectedItems.Count > 0;

    /// <summary>Enables editing and deletion when a rule is selected.</summary>
    private void RuleList_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        EditRuleButton.IsEnabled = DeleteRuleButton.IsEnabled = !_busy && RuleList.SelectedItem is DownloadRule;

    /// <summary>Lets the user select an existing destination folder or create a new one.</summary>
    private string? ChooseFolder(string initialDirectory)
    {
        var dialog = new OpenFolderDialog
        {
            Title = UiText.Text("Choose or create a destination folder"),
            InitialDirectory = initialDirectory.Length == 0 ? _organizer.Folder : initialDirectory
        };
        return dialog.ShowDialog(Window.GetWindow(this)) == true ? dialog.FolderName : null;
    }

    /// <summary>Asks for a destination and moves the selected files as one batch.</summary>
    private async void Move_Click(object sender, RoutedEventArgs e)
    {
        DownloadFile[] files = FileList.SelectedItems.OfType<DownloadFile>().ToArray();
        if (files.Length == 0 || ChooseFolder(_organizer.Folder) is not { } destination)
            return;

        await RunAsync(() =>
        {
            DownloadMoveResult result = _organizer.MoveFiles(files, destination);
            return new LocalizedMessage("Moved {0} · Skipped {1}", result.Moved, result.Skipped);
        });
    }

    /// <summary>Restores the latest successful move and reports how many files were restored or skipped.</summary>
    private async void Undo_Click(object sender, RoutedEventArgs e) => await RunAsync(() =>
    {
        DownloadMoveResult result = _organizer.UndoLastMove();
        return new LocalizedMessage("Restored {0} · Skipped {1}", result.Moved, result.Skipped);
    });

    /// <summary>Opens the editor with a new, paused rule.</summary>
    private void AddRule_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

    /// <summary>Opens the editor with the conditions and destination of the selected rule.</summary>
    private void EditRule_Click(object sender, RoutedEventArgs e)
    {
        if (RuleList.SelectedItem is DownloadRule rule)
            OpenEditor(rule);
    }

    /// <summary>Populates the editor for a new or existing rule and focuses the extension field.</summary>
    private void OpenEditor(DownloadRule? rule)
    {
        _editingRuleId = rule?.Id;
        ExtensionBox.Text = rule?.Extension ?? "";
        NameBox.Text = rule?.NameContains ?? "";
        SetDestination(rule?.Destination ?? "");
        EnabledBox.IsChecked = rule?.Enabled ?? false;
        UiText.SetText(RuleEditorTitle, rule is null ? "Add rule" : "Edit rule");
        RuleBrowser.Visibility = Visibility.Collapsed;
        RuleEditor.Visibility = Visibility.Visible;
        ExtensionBox.Focus();
    }

    /// <summary>Updates the draft rule's destination using the folder picker.</summary>
    private void ChooseDestination_Click(object sender, RoutedEventArgs e)
    {
        if (ChooseFolder(_destination) is { } destination)
            SetDestination(destination);
    }

    /// <summary>Keeps the destination shown in the editor in sync with the draft rule.</summary>
    private void SetDestination(string value)
    {
        _destination = value;
        DestinationText.Text = value;
        DestinationText.ToolTip = value;
    }

    /// <summary>Returns to the rules list after saving or canceling an edit.</summary>
    private void CloseEditor()
    {
        RuleEditor.Visibility = Visibility.Collapsed;
        RuleBrowser.Visibility = Visibility.Visible;
    }

    /// <summary>Closes the editor without saving the draft.</summary>
    private void CancelRule_Click(object sender, RoutedEventArgs e) => CloseEditor();

    /// <summary>Saves the draft and selects the saved rule in the list.</summary>
    private async void SaveRule_Click(object sender, RoutedEventArgs e)
    {
        var rule = new DownloadRule(_editingRuleId ?? Guid.NewGuid(), ExtensionBox.Text, NameBox.Text,
            _destination, EnabledBox.IsChecked == true);
        if (await RunAsync(() =>
            {
                _organizer.SaveRule(rule);
                return "Automatic move rule saved.";
            }))
        {
            await RefreshRulesAsync(rule.Id);
            CloseEditor();
        }
    }

    /// <summary>Confirms the deletion, removes the selected rule, and refreshes the list.</summary>
    private async void DeleteRule_Click(object sender, RoutedEventArgs e)
    {
        if (RuleList.SelectedItem is not DownloadRule rule ||
            MessageBox.Show(Window.GetWindow(this), UiText.Text("Delete this automatic move rule?"),
                UiText.Text("Automatic move rules"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        if (await RunAsync(() =>
            {
                _organizer.DeleteRule(rule.Id);
                return "Automatic move rule deleted.";
            }))
            await RefreshRulesAsync();
    }

    /// <summary>Runs file or rule operations off the UI thread and reports the result in the current language.</summary>
    private async Task<bool> RunAsync(Func<LocalizedMessage> operation)
    {
        if (_busy)
            return false;

        _busy = true;
        IsEnabled = false;
        try
        {
            UiText.SetText(Feedback, await Task.Run(operation));
            return true;
        }
        catch (ArgumentException)
        {
            UiText.SetText(Feedback, RuleEditor.Visibility == Visibility.Visible
                ? "Enter a file extension or name keyword and choose a folder outside the Downloads inbox."
                : "Choose a folder other than the Downloads inbox.");
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            UiText.SetText(Feedback, "Unable to complete the action. Check folder access and try again.");
            return false;
        }
        finally
        {
            IsEnabled = true;
            _busy = false;
            await RefreshAsync();
        }
    }
}
