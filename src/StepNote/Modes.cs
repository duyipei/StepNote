namespace StepNote;
partial class PanelWindow
{
    bool Paragraph => !IsMemo && note.Paragraph;
    Button stepMode = new(), paragraphMode = new();
    FrameworkElement ModeSwitch()
    {
        var strip = Line();
        void Option(string name, bool prose)
        {
            var button = Btn(name, () => SwitchMode(prose), false, prose ? "按原文编辑，保留换行" : "自动分步并显示勾选框");
            button.Foreground = Paragraph == prose ? Ink : Muted;
            if (Paragraph == prose) button.FontWeight = FontWeights.Bold;
            button.Padding = Pad(7, 4); button.MinHeight = 27; button.Margin = new Thickness(0); button.FontSize = 13;
            if (prose) paragraphMode = button; else stepMode = button;
            strip.Children.Add(new Border { Child = button, BorderThickness = new Thickness(0, 0, 0, 2), BorderBrush = Paragraph == prose ? Accent : Brushes.Transparent, Margin = Pad(2, 0) });
        }
        Option("步骤", false); Option("段落", true);
        var border = Rounded(strip, Brushes.Transparent, 0); border.Margin = Pad(3, 0); border.VerticalAlignment = VerticalAlignment.Center;
        return border;
    }
    static string Normal(string x) => x.Replace("\r\n", "\n").Replace('\r', '\n');
    static string PlainRows(List<Part> group)
    {
        var lines = new List<string>();
        for (int i = 0; i < group.Count; i++)
        {
            var p = group[i];
            if (p.Raw != null)
            {
                var parsed = Import.Auto(p.Raw, false);
                if (parsed.Count > 0 && i + parsed.Count <= group.Count && parsed.Select((q, j) => q.Text == group[i + j].Text && q.Kind == group[i + j].Kind).All(v => v))
                {
                    lines.Add(p.Raw); i += parsed.Count - 1; continue;
                }
            }
            lines.Add(p.Kind == "code" ? "~~~" + p.Language + "\n" + p.Text + "\n~~~" : p.Text);
        }
        return string.Join("\n", lines);
    }
    static List<Part> Expand(Part p, bool preserve)
    {
        if (p.Kind == "image") return new() { p };
        if (preserve && p.Original != null && Normal(PlainRows(p.Original)) == Normal(p.Text)) return p.Original;
        var fresh = Import.Auto(p.Text);
        if (fresh.Count == 0 && p.Text.Length > 0) fresh.Add(new Part(p.Text));
        return fresh;
    }
    void SwitchMode(bool prose)
    {
        if (IsMemo || Paragraph == prose) return;
        var converted = new List<Part>();
        if (prose)
        {
            note.BeforeParagraph = note.Index;
            note.ProseIndex = Math.Max(0, note.Rows.Take(note.Index + 1).Count(x => x.Step) - 1);
            var group = new List<Part>();
            void Finish()
            {
                if (group.Count == 0) return;
                converted.Add(new Part(PlainRows(group)) { Original = group.Any(p => p.Text.Length > 0) ? group : null }); group = new();
            }
            foreach (var row in note.Rows)
            {
                if (row.Kind == "image") { Finish(); converted.Add(row); }
                else group.Add(row);
            }
            Finish();
            note.Index = 0;
        }
        else
        {
            var prior = note.Rows.SelectMany(x => x.Original ?? new List<Part>()).Where(x => x.Step).ToList();
            var states = prior.GroupBy(x => x.Text.Trim()).ToDictionary(g => g.Key, g => new Queue<bool>(g.Select(x => x.Done)));
            foreach (var row in note.Rows) converted.AddRange(Expand(row, prior.Count > 0));
            foreach (var step in converted.Where(x => x.Step))
                if (states.TryGetValue(step.Text.Trim(), out var previous) && previous.Count > 0) step.Done = previous.Dequeue();
            if (!converted.Any(p => p.Step) && converted.All(p => p.Kind == "text" && string.IsNullOrWhiteSpace(p.Text))) converted = new() { new Part("", "step") };
            note.Index = Math.Clamp(note.BeforeParagraph, 0, Math.Max(0, converted.Count - 1));
            var indices = converted.Select((row, i) => (row, i)).Where(x => x.row.Step).Select(x => x.i).ToArray();
            if (note.ProseIndex < indices.Length) note.Index = indices[note.ProseIndex];
            if (converted.ElementAtOrDefault(note.Index)?.Step != true) note.Index = Math.Max(0, converted.FindIndex(x => x.Step));
        }
        if (converted.Count == 0) converted.Add(new());
        note.Rows = converted; note.Paragraph = prose; undo.Clear(); undoImage = false;
        (note.Offset, note.OtherOffset) = (note.OtherOffset, note.Offset);
        Build(); Dirty(false); Flush();
    }
}
static partial class Import
{
    public static List<Part> Auto(string input, bool remember = true)
    {
        var s = input.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = s.Split('\n');
        var indent = lines.Where(l => l.Trim() != "").Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        if (indent > 0) s = string.Join("\n", lines.Select(l => l.Length >= indent ? l[indent..] : ""));
        var parts = Parse(s);
        Classify(parts);
        if (remember && parts.Count > 0) parts[0].Raw = input;
        return parts;
    }
    public static void Classify(List<Part> parts)
    {
        bool bullet(Part p) => p.Kind == "text" && Regex.IsMatch(p.Text, @"^(?:[-+*•●▪◦☐✅☑]\s*|\[[ xX]\]\s+)");
        bool action(Part p) => p.Kind == "text" && !string.IsNullOrWhiteSpace(p.Text) && !char.IsWhiteSpace(p.Text[0]) && !p.Text.StartsWith("[图片]") && !Regex.IsMatch(p.Text, @"^(注意|提示|说明|备注|警告|例如|示例|⚠|💡)\s*[:：]?");
        PanelWindow.GroupCommands(parts);
        if (parts.Any(p => p.Step)) return;
        if (parts.Count(p => p.Kind == "head") >= 2)
        {
            foreach (var p in parts.Where(p => p.Kind == "head")) p.Kind = "step";
        }
        else if (parts.Any(bullet))
        {
            foreach (var p in parts.Where(bullet)) p.Kind = "step";
        }
        else
        {
            foreach (var p in parts.Where(action)) p.Kind = "step";
        }
    }
}

