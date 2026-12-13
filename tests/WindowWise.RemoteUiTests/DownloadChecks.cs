using System.IO;
using System.Windows.Controls;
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
        var rule = new DownloadRule(Guid.NewGuid(), "pdf", "invoice", first, true);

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
        Check(File.Exists(Path.Combine(first, "invoice-new.PDF")), "A completed file moves when both conditions match");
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
        Check(reopened.GetRules().Single() == (rule with { Extension = ".pdf", Destination = second, Enabled = false }),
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
        var addRuleButton = (Button)view.FindName("AddRuleButton");
        Check(addRuleButton.Content as string == "Add rule", "Download manager loads its English rule editor action");
        AppText.Current.Language = "ko";
        Check(addRuleButton.Content as string == "규칙 추가", "Download manager switches its rule editor action to Korean");
    }

    /// <summary>Reports a passing behavior check or fails the test with its description.</summary>
    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FAIL: " + message);

        Console.WriteLine("PASS: " + message);
    }
}
