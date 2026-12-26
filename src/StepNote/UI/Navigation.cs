namespace StepNote;
partial class PanelWindow
{
    Button miniBack = new(), miniNext = new();
    Button backStep = new(), forwardStep = new(), splitLines = new();
    TextBlock position = new();
    StackPanel navigator = new();
    void AddNavigation(DockPanel host)
    {
        if (mini) navigator = new StackPanel();
        backStep = ActionButton("left", "", "上一步", () => MoveStep(-1));
        forwardStep = Btn("下一步", () => MoveStep(1));
        forwardStep.FontSize = 12; forwardStep.Foreground = Accent; forwardStep.Padding = Pad(5, 3);
        position = Txt("", 12, true); position.Foreground = Ink; position.TextAlignment = TextAlignment.Center; position.Margin = Pad(3, 0);
        navigator.Children.Add(Rounded(Line(backStep, position, forwardStep), Soft, 10));
        splitLines = Btn("按行分步", MakeList, false, "将每行文字变为可勾选的步骤，保留图片和代码");
        splitLines.Foreground = Accent;
        Add(host, splitLines, Dock.Top);
    }
    void MakeList()
    {
        Snapshot();
        var result = new List<Part>();
        foreach (var p in note.Rows)
        {
            if (p.Kind != "text") { result.Add(p); continue; }
            var parts = Import.Parse(p.Text);
            if (parts.Any(x => x.Step))
            {
                result.AddRange(parts); continue;
            }
            foreach (var text in parts)
            {
                if (text.Kind == "text" || text.Kind == "head") text.Kind = "step";
                result.Add(text);
            }
        }
        if (!result.Any(p => p.Step)) result.Insert(0, new Part("", "step"));
        note.Rows = result; note.Index = result.FindIndex(x => x.Step); note.Offset = 0;
        Changed(result[note.Index]);
    }
    void RefreshNavigation()
    {
        var (rangeStart, rangeEnd) = Drill ? DrillChildRange() : Paragraph ? (-1, -1) : (0, note.Rows.Count);
        int n = Paragraph ? Math.Max(1, anchors.Count) : Drill ? (rangeStart >= 0 ? rangeEnd - rangeStart : 0) : note.Total;
        navigator.Visibility = !mini && n > 0 ? Visibility.Visible : Visibility.Collapsed;
        splitLines.Visibility = !Drill && n == 0 && (!IsMemo || !note.Blank) ? Visibility.Visible : Visibility.Collapsed;
        splitLines.Content = note.Blank ? "＋ 添加第一步" : "按行分步";
        int current = Paragraph ? note.ProseIndex + 1
            : Drill ? Math.Max(1, note.Rows.Take(Math.Clamp(note.Index, 0, note.Rows.Count - 1) + 1).Skip(Math.Max(0, rangeStart)).Count(r => r.Step))
            : Math.Max(1, note.Rows.Take(note.Index + 1).Count(r => r.TopStep));
        position.Text = $"{current} / {n}";
        if (mini && n > 0) Status($"{current} / {n}");
        backStep.IsEnabled = current > 1;
        forwardStep.IsEnabled = n > 0;
        if (forwardStep.Tag is not bool add || add != (current >= n))
        {
            forwardStep.Tag = current >= n;
            forwardStep.Content = current < n ? DrawIcon("right") : DrawIcon("plus", Accent, 17);
            forwardStep.ToolTip = current < n ? "下一步" : "添加下一步";
            System.Windows.Automation.AutomationProperties.SetName(forwardStep, forwardStep.ToolTip.ToString()!);
        }
        backStep.Opacity = backStep.IsEnabled ? 1 : .38;
        forwardStep.Opacity = forwardStep.IsEnabled ? 1 : .38;
        if (mini)
        {
            miniBack.Visibility = miniNext.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (n == 0) Status("全文");
            miniBack.IsEnabled = backStep.IsEnabled; miniNext.IsEnabled = forwardStep.IsEnabled;
            miniNext.Content = current < n ? "下一步  ›" : "＋ 下一步";
            miniBack.Opacity = backStep.Opacity; miniNext.Opacity = forwardStep.Opacity;
        }
        if (Paragraph) return;
        foreach (DockPanel panel in rows.Children.OfType<DockPanel>())
        {
            if (panel.Tag is Part step && step.Step)
            {
                bool active = note.Rows.ElementAtOrDefault(note.Index) == step;
                if (panel.Children.OfType<CheckBox>().FirstOrDefault() is CheckBox c && !step.Done) c.BorderBrush = active ? Accent : Brush("#B9B3AA");
                panel.Background = Brushes.Transparent;
            }
        }
    }
    void NavigateTo(int index)
    {
        note.Index = index;
        if (mini) Render();
        else
        {
            UpdateLayout(); RefreshNavigation();
            var row = rows.Children.OfType<DockPanel>().FirstOrDefault(x => x.Tag == note.Rows.ElementAtOrDefault(index));
            if (row != null) scroll.ScrollToVerticalOffset(Math.Max(0, row.TranslatePoint(new Point(0, 0), rows).Y - 6));
        }
        Dirty(false);
    }
}

