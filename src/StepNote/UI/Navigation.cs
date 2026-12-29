namespace StepNote;
partial class PanelWindow
{
    Button miniBack = new(), miniNext = new();
    Button backStep = new(), forwardStep = new(), splitLines = new();
    TextBlock position = new();
    StackPanel navigator = new();
    Border nav = new();

    // A short checklist can show which individual steps are done, including out-of-order checks.
    // Keep a continuous meter for long notes where individual targets would become too small.
    void RefreshMilestones(int total)
    {
        milestones.Children.Clear();
        progress.Opacity = 1;
        if (countLine.Visibility != Visibility.Visible || total is < 2 or > 12) return;
        var range = Drill ? DrillChildRange() : (0, note.Rows.Count);
        for (int i = range.Item1; i < range.Item2; i++)
        {
            var part = note.Rows[i];
            if (!Drill && !part.TopStep) continue;
            var index = i;
            var name = $"第 {milestones.Children.Count + 1} 步 · {(part.Done ? "已完成" : "未完成")}";
            var button = new Button
            {
                Template = (ControlTemplate)Application.Current.FindResource("Milestone"),
                Background = part.Done ? progress.Foreground : Rule,
                Cursor = Cursors.Hand, ToolTip = name, Focusable = false
            };
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            button.Click += (_, _) => NavigateTo(index);
            milestones.Children.Add(button);
        }
        if (milestones.Children.Count == total) progress.Opacity = 0;
        else milestones.Children.Clear();
    }
    void AddNavigation(DockPanel host)
    {
        if (mini) navigator = new StackPanel();
        backStep = ActionButton("left", "", "上一步", () => MoveStep(-1));
        forwardStep = Btn("", () => MoveStep(1));
        backStep.Padding = forwardStep.Padding = Pad(5, 4);
        backStep.MinWidth = forwardStep.MinWidth = 28;
        position = Txt("", 13, true, Body);
        position.TextAlignment = TextAlignment.Center;
        position.MinWidth = 34;
        nav = Rounded(Line(backStep, position, forwardStep), Chrome, 9);
        nav.BorderThickness = new Thickness(1);
        nav.BorderBrush = Rule;
        navigator.Children.Add(nav);
        splitLines = Btn("按行分步", MakeList, false, "将每行文字变为可勾选的步骤，保留图片和代码");
        splitLines.Foreground = Strong;
        splitLines.Background = Tint;
        splitLines.FontSize = 12;
        if (IsMemo && !mini) navigator.Children.Add(splitLines);
        else Add(host, splitLines, Dock.Top);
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
        bool split = !Drill && n == 0 && (!IsMemo || !note.Blank);
        navigator.Visibility = !mini && (n > 0 || IsMemo && split) ? Visibility.Visible : Visibility.Collapsed;
        nav.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        splitLines.Visibility = split ? Visibility.Visible : Visibility.Collapsed;
        splitLines.Content = note.Blank ? "＋ 添加第一步" : "按行分步";
        int current = Paragraph ? note.ProseIndex + 1
            : Drill ? Math.Max(1, note.Rows.Take(Math.Clamp(note.Index, 0, note.Rows.Count - 1) + 1).Skip(Math.Max(0, rangeStart)).Count(r => r.Step))
            : Math.Max(1, note.Rows.Take(note.Index + 1).Count(r => r.TopStep));
        position.Text = $"{current} / {n}";
        if (mini && n > 0) Status($"{current} / {n}");
        backStep.IsEnabled = current > 1;
        forwardStep.IsEnabled = n > 0;
        bool add = current >= n;
        if (forwardStep.Tag is not bool previous || previous != add)
        {
            forwardStep.Tag = add;
            forwardStep.Content = add ? DrawIcon("plus", Accent, 16) : DrawIcon("right", Body, 16);
        }
        forwardStep.ToolTip = Paragraph ? add ? "添加段落" : "下一段" : add ? "添加下一步" : "下一步";
        backStep.ToolTip = Paragraph ? "上一段" : "上一步";
        position.ToolTip = Paragraph ? $"当前第 {current} 段" : $"正在查看第 {current} 步";
        System.Windows.Automation.AutomationProperties.SetName(forwardStep, (string)forwardStep.ToolTip);
        System.Windows.Automation.AutomationProperties.SetName(backStep, (string)backStep.ToolTip);
        backStep.Opacity = backStep.IsEnabled ? 1 : .38;
        forwardStep.Opacity = forwardStep.IsEnabled ? 1 : .38;
        if (mini)
        {
            miniBack.Visibility = miniNext.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (n == 0) Status("全文");
            miniBack.IsEnabled = backStep.IsEnabled; miniNext.IsEnabled = forwardStep.IsEnabled;
            miniNext.Content = Paragraph ? add ? "＋ 新段落" : "下一段  ›" : add ? "＋ 下一步" : "下一步  ›";
            miniBack.Opacity = backStep.Opacity; miniNext.Opacity = forwardStep.Opacity;
        }
        if (Paragraph) return;
        var selected = note.Rows.ElementAtOrDefault(note.Index);
        if (selected is { Step: false } && note.Index >= 0)
            selected = note.Rows.Take(note.Index + 1).LastOrDefault(p => p.Step);
        rows.SelectStep(note.Blank || mini ? null : selected);
    }
    void NavigateTo(int index)
    {
        note.Index = index;
        if (mini) Render();
        else
        {
            UpdateLayout(); RefreshNavigation();
            var row = rows.Children.OfType<DockPanel>().FirstOrDefault(x => x.Tag == note.Rows.ElementAtOrDefault(index));
            if (row != null) scroll.ScrollToVerticalOffset(Math.Max(0, row.TranslatePoint(new Point(0, 0), rows).Y - 10));
        }
        Dirty(false);
    }
}
