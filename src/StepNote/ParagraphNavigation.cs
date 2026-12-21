namespace StepNote;
partial class PanelWindow
{
    readonly List<(Part part, int offset)> anchors = new();
    bool jumping;
    void ScanParagraphs()
    {
        anchors.Clear();
        if (!Paragraph) return;
        foreach (var p in note.Rows)
        {
            if (p.Kind == "image") continue;
            var document = p.Text;
            var numbered = new List<int>(); var paragraphs = new List<int>(); var lines = new List<int>();
            bool fence = false, blank = true;
            foreach (Match m in Regex.Matches(document, @"(?m)^[^\n]*"))
            {
                string line = m.Value.TrimEnd('\r');
                if (line.TrimStart().StartsWith("~~~") || line.TrimStart().StartsWith(new string((char)96, 3))) { fence = !fence; continue; }
                if (fence) continue;
                if (string.IsNullOrWhiteSpace(line)) { blank = true; continue; }
                if (blank) paragraphs.Add(m.Index);
                blank = false;
                if (char.IsWhiteSpace(line[0])) continue;
                lines.Add(m.Index);
                if (Regex.IsMatch(line, @"^(?:#{1,6}\s*)?(?:\*\*)?(?:第\s*[一二三四五六七八九十百零〇\d]+\s*步|步骤\s*[一二三四五六七八九十\d]+|step\s*\d+|[（(]\d+[）)]|[一二三四五六七八九十\d]+[.．、）)](?!\d)|[①-⑳]|[-+*•]\s+)", RegexOptions.IgnoreCase)) numbered.Add(m.Index);
            }
            var starts = numbered.Count > 0 ? numbered : paragraphs.Count > 1 ? paragraphs : lines;
            if (starts.Count == 0)
            {
                if (document.Length == 0 && anchors.Count > 0 && note.Rows.ElementAtOrDefault(note.Rows.IndexOf(p) - 1)?.Kind == "image") continue;
                starts.Add(0);
            }
            foreach (int offset in starts) anchors.Add((p, offset));
        }
        note.ProseIndex = Math.Clamp(note.ProseIndex, 0, Math.Max(0, anchors.Count - 1));
    }
    void ProsePosition(Part p, int caret)
    {
        if (!Paragraph || jumping || !editors.ContainsKey(p)) return;
        int index = anchors.FindLastIndex(a => a.part == p && a.offset <= caret);
        if (index < 0) index = anchors.FindIndex(a => a.part == p);
        if (index < 0 || index == note.ProseIndex) return;
        note.ProseIndex = index; RefreshNavigation(); Dirty(false);
    }
    void JumpProse(int index)
    {
        if (!Paragraph || index < 0 || index >= anchors.Count) return;
        var (p, offset) = anchors[index];
        if (!editors.TryGetValue(p, out var box)) return;
        jumping = true;
        try
        {
            note.ProseIndex = index; RefreshNavigation(); EditText(box); box.Focus(); box.CaretIndex = Math.Min(offset, box.Text.Length);
            UpdateLayout();
            var rect = box.GetRectFromCharacterIndex(box.CaretIndex);
            if (!rect.IsEmpty)
            {
                var top = box.TranslatePoint(rect.TopLeft, rows);
                scroll.ScrollToVerticalOffset(Math.Max(0, top.Y - 6));
            }
            Dirty(false);
        }
        finally { jumping = false; }
    }
    void NewParagraph(TextBox? source = null)
    {
        Snapshot();
        int i = note.Rows.Count;
        var fresh = new Part();
        if (source != null)
        {
            var p = editors.First(x => x.Value == source).Key;
            i = note.Rows.IndexOf(p) + 1;
            int caret = source.CaretIndex;
            fresh.Text = p.Text[caret..]; p.Text = p.Text[..caret];
            if (p.Original != null)
            {
                int k = Import.Auto(p.Text).Count;
                fresh.Original = p.Original.Skip(k).ToList(); p.Original = p.Original.Take(k).ToList();
            }
        }
        else if (note.Rows.LastOrDefault() is { Kind: "text", Text: "" } tail && note.Rows.ElementAtOrDefault(i - 2)?.Kind == "image")
        {
            fresh = tail; note.Rows.RemoveAt(--i);
            fresh.Kind = "paragraph";
        }
        note.Rows.Insert(i, fresh); Changed();
        int index = anchors.FindIndex(a => a.part == fresh);
        if (index >= 0)
        {
            JumpProse(index);
            var current = scroll;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                if (Paragraph && current == scroll && editors.ContainsKey(fresh) && !library && !edge) JumpProse(index);
            }));
        }
    }
}
