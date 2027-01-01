namespace StepNote;

/// <summary>Hooks the UI tests use to drive the real window without going through dialogs.</summary>
partial class PanelWindow
{
    internal Note NoteForTest => note;
    internal string DueChipForTest => dueChip.IsVisible ? DueLabel() : "";
    internal int StepChipCountForTest => stepDueChips.Count;
    internal bool DueChipExists => dueChip.Parent != null;
    internal bool BlankForTest => note.Blank;

    internal void LoadNoteForTest(Note n) => Open(n);
    /// <summary>A fresh draft built exactly like the app's first open (no Open() call involved).</summary>
    internal void BuildFreshForTest() => Build();
    internal void RebuildForTest() { Render(); UpdateCount(); }
    internal void SaveForTest() => Flush();
    internal void PushCalendarForTest() => PushCalendar();
    internal void OpenLibraryForTest() => Library();

    /// <summary>Text shown on the deadline chip, as the user reads it.</summary>
    internal string DueLabel() => dueChipText.Text;

    /// <summary>Per-row text of the directory list, in the order it is drawn.</summary>
    internal List<string> LibraryRowsForTest() => Descendants(shell)
        .OfType<TextBlock>()
        .Where(t => t.FontSize is >= 13.5 and <= 14.5 && t.Text.Length > 0)
        .Select(t => t.Text)
        .ToList();

    internal List<string> LibraryHeadingsForTest() => Descendants(shell)
        .OfType<TextBlock>()
        .Select(t => t.Text)
        .Where(t => t is "接下来" or "进行中" or "最近编辑" or "置顶")
        .ToList();

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var deep in Descendants(child)) yield return deep;
        }
    }
}
