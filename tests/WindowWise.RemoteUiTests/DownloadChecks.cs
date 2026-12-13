using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using WindowWise.Localization;
using WindowWise.Services;
using WindowWise.Views;

internal static class DownloadChecks
{
    /// <summary>Verifies download moves, rule persistence, undo, and localization with isolated files.</summary>
    public static void Run()
    {
        string root = Path.Combine(Environment.CurrentDirectory, "artifacts", "download-checks", Guid.NewGuid().ToString("N"));
        string inbox = Directory.CreateDirectory(Path.Combine(root, "Downloads")).FullName;
        string first = Directory.CreateDirectory(Path.Combine(root, "Invoices")).FullName;
        string second = Directory.CreateDirectory(Path.Combine(root, "Saved invoices")).FullName;
        string preferences = Path.Combine(root, "download-rules.json");
        using var organizer = new DownloadOrganizer(inbox, preferences);
        var rule = new DownloadRule(Guid.NewGuid(), "invoice", first, true);

        File.WriteAllText(Path.Combine(inbox, "old-invoice.pdf"), "existing");
        organizer.SaveRule(rule);
        string locked = Path.Combine(inbox, "invoice-new.PDF");
        string partial = Path.Combine(inbox, "invoice.pdf.crdownload");
        File.WriteAllText(partial, "incomplete");
        File.WriteAllText(Path.Combine(inbox, "report.pdf"), "does not match keyword");
        using (var writer = File.Open(locked, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            writer.WriteByte(1);
            writer.Flush();
            organizer.Scan();
            organizer.Scan();
            Check(File.Exists(locked), "A file still open for writing stays in Downloads");
        }
        organizer.Scan();
        organizer.Scan();
        Check(File.Exists(Path.Combine(first, "invoice-new.PDF")), "A completed file moves when its name matches");
        Check(File.Exists(partial) && File.Exists(Path.Combine(inbox, "report.pdf")) &&
            File.Exists(Path.Combine(inbox, "old-invoice.pdf")), "Temporary, unrelated and pre-existing files stay in Downloads");

        organizer.SaveRule(rule with { Destination = second });
        string duplicate = Path.Combine(inbox, "invoice-duplicate.pdf");
        File.WriteAllText(duplicate, "keep inbox version");
        File.WriteAllText(Path.Combine(second, "invoice-duplicate.pdf"), "keep destination version");
        string edited = Path.Combine(inbox, "invoice-edited.pdf");
        File.WriteAllText(edited, "route to edited folder");
        organizer.Scan();
        organizer.Scan();
        Check(File.Exists(Path.Combine(second, "invoice-edited.pdf")), "Editing a rule updates the destination");
        Check(File.Exists(duplicate) && File.ReadAllText(Path.Combine(second, "invoice-duplicate.pdf")) == "keep destination version",
            "Automatic moves preserve both files on a name collision");
        Check(organizer.UndoLastMove() == new DownloadMoveResult(1, 0), "Automatic moves can be undone");
        organizer.Scan();
        organizer.Scan();
        Check(File.Exists(edited), "Undo does not send the restored file through the active rule again");

        organizer.SaveRule(rule with { Destination = second, Enabled = false });
        using var reopened = new DownloadOrganizer(inbox, preferences);
        Check(reopened.GetRules().Single() == (rule with { Destination = second, Enabled = false }),
            "Rule edits and paused state persist after reopening");
        string paused = Path.Combine(inbox, "invoice-paused.pdf");
        File.WriteAllText(paused, "do not move");
        reopened.Scan();
        reopened.Scan();
        Check(File.Exists(paused), "Paused rules do not move new downloads");
        reopened.DeleteRule(rule.Id);
        using var afterDeletion = new DownloadOrganizer(inbox, preferences);
        Check(afterDeletion.GetRules().Length == 0, "Rule deletion persists");

        var existing = afterDeletion.ListFiles().Single(file => file.Name == "old-invoice.pdf");
        Check(afterDeletion.MoveFiles([existing], second) == new DownloadMoveResult(1, 0) &&
            afterDeletion.UndoLastMove() == new DownloadMoveResult(1, 0) && File.Exists(existing.Path),
            "Existing files can be moved manually and restored");

        var view = new DownloadManagerView(afterDeletion);
        Check(view.FindResource(typeof(ScrollBar)) is Style scrollBarStyle &&
            ReferenceEquals(scrollBarStyle.BasedOn, view.FindResource("VerticalScrollBarStyle")),
            "The download manager uses the shared themed scrollbar");
        VerifyFileSelection(view, inbox);
        var addRuleButton = (Button)view.FindName("AddRuleButton");
        Check(addRuleButton.Content as string == "Add rule", "Download manager loads its English rule editor action");
        VerifySaveButton(view, afterDeletion, second);
        VerifyLegacyRules(inbox, root, first);
        AppText.Current.Language = "ko";
        Check(addRuleButton.Content as string == "규칙 추가", "Download manager switches its rule editor action to Korean");
        Check(((CheckBox)view.FindName("SelectAllFiles")).Content as string == "전체 선택",
            "The select-all checkbox switches to Korean");
    }

    /// <summary>Verifies that checkboxes support independent selections and long lists keep a usable scrollbar thumb.</summary>
    private static void VerifyFileSelection(DownloadManagerView view, string inbox)
    {
        var fileList = (ListBox)view.FindName("FileList");
        var move = (Button)view.FindName("MoveButton");
        var selectAll = (CheckBox)view.FindName("SelectAllFiles");
        var all = (IToggleProvider)new CheckBoxAutomationPeer(selectAll);
        DownloadFile[] files = Enumerable.Range(1, 400)
            .Select(number => new DownloadFile(Path.Combine(inbox, $"sample-{number}.pdf"), 1, DateTime.UtcNow))
            .ToArray();
        fileList.ItemsSource = files;
        view.Measure(new Size(920, 540));
        view.Arrange(new Rect(0, 0, 920, 540));
        view.UpdateLayout();

        var firstRow = (ListBoxItem)fileList.ItemContainerGenerator.ContainerFromIndex(0);
        var secondRow = (ListBoxItem)fileList.ItemContainerGenerator.ContainerFromIndex(1);
        var first = (IToggleProvider)new CheckBoxAutomationPeer(VisualChildren<CheckBox>(firstRow).Single());
        var second = (IToggleProvider)new CheckBoxAutomationPeer(VisualChildren<CheckBox>(secondRow).Single());
        first.Toggle();
        second.Toggle();
        Check(fileList.SelectedItems.Cast<DownloadFile>().SequenceEqual(files.Take(2)) && move.IsEnabled,
            "Checking two rows selects both files for a batch move");
        first.Toggle();
        Check(first.ToggleState == System.Windows.Automation.ToggleState.Off &&
            fileList.SelectedItems.Count == 1 && ReferenceEquals(fileList.SelectedItem, files[1]),
            "Unchecking one file preserves the other selection");
        second.Toggle();
        Check(fileList.SelectedItems.Count == 0 && !move.IsEnabled,
            "Unchecking every file disables the move action");

        all.Toggle();
        Check(fileList.SelectedItems.Count == files.Length && selectAll.IsChecked == true && move.IsEnabled,
            "Select all includes every file, even rows outside the viewport");
        first.Toggle();
        Check(fileList.SelectedItems.Count == files.Length - 1 && selectAll.IsChecked is null,
            "The header shows a partial selection after unchecking a row");
        all.Toggle();
        Check(fileList.SelectedItems.Count == files.Length && selectAll.IsChecked == true,
            "Toggling the partial checkbox selects the full list");
        all.Toggle();
        Check(fileList.SelectedItems.Count == 0 && selectAll.IsChecked == false && !move.IsEnabled,
            "Unchecking the header clears all selected files");

        ScrollBar scrollBar = VisualChildren<ScrollBar>(fileList).Single(bar => bar.Orientation == Orientation.Vertical);
        var track = (Track)scrollBar.Template.FindName("PART_Track", scrollBar);
        Check(scrollBar.Maximum > 0 && track.Thumb.ActualHeight >= 48,
            "A long download list keeps a vertical thumb at least 48 device-independent pixels high");
        fileList.ItemsSource = null;
        Check(!selectAll.IsEnabled && selectAll.IsChecked == false, "The header checkbox is disabled when the list is empty");
    }

    /// <summary>Finds controls generated by a WPF template inside an arranged view.</summary>
    private static IEnumerable<T> VisualChildren<T>(DependencyObject root) where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
                yield return match;
            foreach (T descendant in VisualChildren<T>(child))
                yield return descendant;
        }
    }

    /// <summary>Exercises the editor's destination display and verifies a saved name rule moves different file types.</summary>
    private static void VerifySaveButton(DownloadManagerView view, DownloadOrganizer organizer, string destination)
    {
        var add = (Button)view.FindName("AddRuleButton");
        var save = (Button)view.FindName("SaveRuleButton");
        var editor = (ScrollViewer)view.FindName("RuleEditor");
        var ruleList = (ListBox)view.FindName("RuleList");
        var apply = (Button)view.FindName("ApplyRuleButton");
        var path = (TextBlock)view.FindName("DestinationPathText");
        var rule = new DownloadRule(Guid.NewGuid(), "previous", destination, false);
        organizer.SaveRule(rule);
        File.WriteAllText(Path.Combine(organizer.Folder, "after-save-old.pdf"), "existing");
        var frame = new DispatcherFrame();
        var timeout = DateTime.UtcNow.AddSeconds(4);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += (_, _) =>
        {
            if (editor.Visibility == Visibility.Collapsed || DateTime.UtcNow > timeout)
                frame.Continue = false;
        };
        Dispatcher.CurrentDispatcher.BeginInvoke(() =>
        {
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(view.FindName("ExtensionBox") is null && view.FindName("DestinationBox") is null &&
                path.Visibility == Visibility.Collapsed && path.Text.Length == 0,
                "New rules show only the name input and hide the destination until a folder is picked");
            ((Button)view.FindName("CancelRuleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ruleList.ItemsSource = organizer.GetRules();
            ruleList.SelectedIndex = 0;
            ((Button)view.FindName("EditRuleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(path.Visibility == Visibility.Visible && path.Text == destination,
                "Editing an existing destination displays its path as text");
            ((TextBox)view.FindName("NameBox")).Text = "after-save";
            ((CheckBox)view.FindName("EnabledBox")).IsChecked = true;
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            timer.Start();
        });
        Dispatcher.PushFrame(frame);
        timer.Stop();

        Check(editor.Visibility == Visibility.Collapsed &&
            ruleList.SelectedItem is DownloadRule { Enabled: true, NameContains: "after-save" } &&
            apply.IsEnabled, "Saving a name rule selects it, activates it, and offers a one-time apply action");
        DownloadRule savedRule = organizer.GetRules().Single();
        Check(organizer.PreviewRule(savedRule).Any(file => file.Name == "after-save-old.pdf"),
            "The selected rule previews existing matches without moving them");
        string[] incoming = ["after-save.pdf", "after-save.png", "AFTER-SAVE.ZIP", "after-save"];
        foreach (string file in incoming)
            File.WriteAllText(Path.Combine(organizer.Folder, file), "new file");
        File.WriteAllText(Path.Combine(organizer.Folder, "other-name.pdf"), "different name");
        organizer.Scan();
        organizer.Scan();
        Check(incoming.All(file => File.Exists(Path.Combine(destination, file))) &&
            File.Exists(Path.Combine(organizer.Folder, "after-save-old.pdf")) &&
            File.Exists(Path.Combine(organizer.Folder, "other-name.pdf")),
            "The saved rule moves new matching names across file types and leaves existing or unrelated files in place");
    }

    /// <summary>Verifies legacy extension filters pause without interrupting saved name-only rules.</summary>
    private static void VerifyLegacyRules(string inbox, string root, string destination)
    {
        string settings = Path.Combine(root, "legacy-rules.json");
        var legacy = new[]
        {
            new { Id = Guid.NewGuid(), Extension = ".pdf, .png", NameContains = "", Destination = destination, Enabled = true },
            new { Id = Guid.NewGuid(), Extension = ".pdf", NameContains = "legacy", Destination = destination, Enabled = true },
            new { Id = Guid.NewGuid(), Extension = "", NameContains = "unrestricted", Destination = destination, Enabled = true }
        };
        File.WriteAllText(settings, JsonSerializer.Serialize(legacy));
        using var organizer = new DownloadOrganizer(inbox, settings);
        DownloadRule[] rules = organizer.GetRules();
        Check(rules.Length == 3 && !rules[0].Enabled && !rules[1].Enabled && rules[2].Enabled &&
            organizer.PreviewRule(rules[0]).Length == 0,
            "Extension-based legacy rules pause and blank keywords never match every download");
        organizer.Scan();
        File.WriteAllText(Path.Combine(inbox, "legacy-review.pdf"), "wait for review");
        File.WriteAllText(Path.Combine(inbox, "unrestricted.xlsx"), "name-only rule");
        organizer.Scan();
        organizer.Scan();
        Check(File.Exists(Path.Combine(inbox, "legacy-review.pdf")) &&
            File.Exists(Path.Combine(destination, "unrestricted.xlsx")),
            "Legacy rules using only a name continue moving matching files");
    }

    /// <summary>Reports a passing behavior check or fails the test with its description.</summary>
    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FAIL: " + message);

        Console.WriteLine("PASS: " + message);
    }
}
