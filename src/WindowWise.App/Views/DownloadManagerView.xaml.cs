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
    private bool _busy;
    private bool _refreshing;
    private bool _syncingSelectAll;

    /// <summary>Initializes the downloads and rules panels and refreshes them while the page is open.</summary>
    public DownloadManagerView(DownloadOrganizer organizer)
    {
        _organizer = organizer;
        InitializeComponent();
        FileList.ItemContainerGenerator.ItemsChanged += (_, _) => UpdateFileSelection();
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

    /// <summary>Updates the toolbar when the selection changes.</summary>
    private void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateFileSelection();

    /// <summary>Selects every displayed file, or clears the selection when all files are already selected.</summary>
    private void SelectAllFiles_Toggled(object sender, RoutedEventArgs e)
    {
        if (_syncingSelectAll || _busy || FileList.Items.Count == 0)
            return;

        if (FileList.SelectedItems.Count == FileList.Items.Count)
            FileList.UnselectAll();
        else
            FileList.SelectAll();
    }

    /// <summary>Reflects empty, partial, and full selections in the header checkbox.</summary>
    private void UpdateFileSelection()
    {
        int selected = FileList.SelectedItems.Count;
        int total = FileList.Items.Count;
        MoveButton.IsEnabled = !_busy && selected > 0;
        SelectAllFiles.IsEnabled = !_busy && total > 0;

        _syncingSelectAll = true;
        try
        {
            SelectAllFiles.IsChecked = selected == 0 ? false : selected == total ? true : null;
        }
        finally
        {
            _syncingSelectAll = false;
        }
    }

    /// <summary>Enables the available actions when a rule is selected.</summary>
    private void RuleList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        DownloadRule? rule = RuleList.SelectedItem as DownloadRule;
        EditRuleButton.IsEnabled = DeleteRuleButton.IsEnabled = !_busy && rule is not null;
        ApplyRuleButton.IsEnabled = !_busy && rule is { NameContains.Length: > 0 };
    }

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

        await MoveWithFeedbackAsync(files, destination);
    }

    /// <summary>Moves a batch and reports how many files were moved or skipped.</summary>
    private Task<bool> MoveWithFeedbackAsync(DownloadFile[] files, string destination) => RunAsync(() =>
    {
        DownloadMoveResult result = _organizer.MoveFiles(files, destination);
        return new LocalizedMessage("Moved {0} · Skipped {1}", result.Moved, result.Skipped);
    });

    /// <summary>Previews and confirms a one-time application of the selected rule to existing files.</summary>
    private async void ApplyRule_Click(object sender, RoutedEventArgs e)
    {
        if (RuleList.SelectedItem is not DownloadRule { NameContains.Length: > 0 } rule)
            return;

        DownloadFile[] files = [];
        bool ready = await RunAsync(() =>
        {
            files = _organizer.PreviewRule(rule);
            return files.Length == 0
                ? "No existing downloads match this rule."
                : new LocalizedMessage("Matching files: {0}", files.Length);
        });
        if (!ready || files.Length == 0 ||
            MessageBox.Show(Window.GetWindow(this),
                UiText.Text("Move {0} matching files to {1}?", files.Length, rule.Destination),
                UiText.Text("Apply to existing files"), MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        await MoveWithFeedbackAsync(files, rule.Destination);
    }

    /// <summary>Restores the latest successful move and reports how many files were restored or skipped.</summary>
    private async void Undo_Click(object sender, RoutedEventArgs e) => await RunAsync(() =>
    {
        DownloadMoveResult result = _organizer.UndoLastMove();
        return new LocalizedMessage("Restored {0} · Skipped {1}", result.Moved, result.Skipped);
    });

    /// <summary>Opens the editor with a new rule enabled for future downloads.</summary>
    private void AddRule_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

    /// <summary>Opens the editor with the conditions and destination of the selected rule.</summary>
    private void EditRule_Click(object sender, RoutedEventArgs e)
    {
        if (RuleList.SelectedItem is DownloadRule rule)
            OpenEditor(rule);
    }

    /// <summary>Populates the editor for a new or existing rule and focuses the file name field.</summary>
    private void OpenEditor(DownloadRule? rule)
    {
        _editingRuleId = rule?.Id;
        NameBox.Text = rule?.NameContains ?? "";
        ShowDestination(rule?.Destination ?? "");
        EnabledBox.IsChecked = rule?.Enabled ?? true;
        UiText.SetText(RuleEditorTitle, rule is null ? "Add rule" : "Edit rule");
        RuleBrowser.Visibility = Visibility.Collapsed;
        RuleEditor.Visibility = Visibility.Visible;
        NameBox.Focus();
    }

    /// <summary>Updates the draft rule's destination using the folder picker.</summary>
    private void ChooseDestination_Click(object sender, RoutedEventArgs e)
    {
        if (ChooseFolder(DestinationPathText.Text) is { } destination)
            ShowDestination(destination);
    }

    /// <summary>Displays the selected folder path only when a destination has been chosen.</summary>
    private void ShowDestination(string path)
    {
        DestinationPathText.Text = path;
        DestinationPathText.Visibility = path.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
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
        var rule = new DownloadRule(_editingRuleId ?? Guid.NewGuid(), NameBox.Text,
            DestinationPathText.Text, EnabledBox.IsChecked == true);
        if (await RunAsync(() =>
            {
                _organizer.SaveRule(rule);
                return rule.Enabled ? "Rule saved. It will move new matching downloads." : "Rule saved and paused.";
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
                ? "Enter part of the file name and choose a destination other than Downloads."
                : "Choose a folder other than the Downloads inbox.");
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            UiText.SetText(Feedback, "The folder is unavailable. Choose an existing folder and try again.");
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
            UpdateFileSelection();
            await RefreshAsync();
        }
    }
}
