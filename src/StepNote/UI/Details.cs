namespace StepNote;

partial class PanelWindow
{
    static Border Surface(UIElement child, bool top) => new()
    {
        Child = child, Background = top ? Paper : Chrome, BorderBrush = Rule,
        BorderThickness = new Thickness(0, top ? 0 : 1, 0, top ? 1 : 0),
        CornerRadius = top ? new CornerRadius(15, 15, 0, 0) : new CornerRadius(0, 0, 15, 15)
    };

    void Header(DockPanel root)
    {
        var h = new DockPanel { Margin = new Thickness(10, mini ? 5 : 9, 9, mini ? 5 : 9), Background = Brushes.Transparent };
        Add(root, Surface(h, true), Dock.Top);
        h.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed && !passing) DragMove(); };
        var right = Line();
        if (mini) right.Children.Add(ActionButton("expand", "", "展开全文", Mini, Accent));
        var ai = ActionButton("spark", "AI", note.AiOriginal == null ? "AI 分析" : "查看原文 · 重新分析",
            () => OpenAnalysis(original: note.AiOriginal != null), Strong);
        if (CanAnalyze && (Ready || note.AiOriginal != null))
        {
            ai.Background = Tint;
            right.Children.Add(ai);
        }
        var toolbar = ActionButton("bar", "", clean ? "显示底部工具栏" : "隐藏底部工具栏", ToggleToolbar, clean ? Accent : Muted);
        if (!mini && !library) right.Children.Add(toolbar);
        right.Children.Add(ActionButton("dock", "", "贴边收纳到屏幕右侧", DockEdge));
        var pin = ActionButton("pin", "", prefs.Pin ? "取消置顶" : "始终置顶", () =>
        {
            prefs.Pin = !prefs.Pin;
            Topmost = prefs.Pin && !testing;
            Dirty(false);
            Build();
        }, prefs.Pin ? Accent : Body);
        if (prefs.Pin) pin.Background = Tint;
        right.Children.Add(pin);
        right.Children.Add(ActionButton("more", "", "更多操作", () => More(h)));
        right.Children.Add(ActionButton("hide", "", "隐藏  Alt+" + prefs.ShowKey, () => { Flush(); Hide(); }));
        Add(h, right, Dock.Right);
        var open = ActionButton(library ? "left" : "library", "", library ? "返回编辑" : "目录  Ctrl+O", Library);
        open.Margin = new Thickness(0, 0, 6, 0);
        Add(h, open, Dock.Left);
        bool modes = !library && !mini && !IsMemo;
        if (modes)
        {
            h.LastChildFill = false;
            Add(h, ModeSwitch(), Dock.Left);
        }
        else
        {
            var name = Txt(mini ? note.Label : library ? "目录" : "备忘录", mini ? 13 : 15, true);
            name.Margin = new Thickness(0, 0, 5, 0);
            h.Children.Add(name);
        }
        void Fit()
        {
            double w = Width;
            ((StackPanel)ai.Content).Children[1].Visibility = w >= 368 ? Visibility.Visible : Visibility.Collapsed;
            toolbar.Visibility = w >= (ai.Parent == null ? 365 : 430) || (clean && ai.Parent == null) ? Visibility.Visible : Visibility.Collapsed;
            bool tight = w < (mini ? 315 : 360);
            foreach (var button in right.Children.OfType<Button>())
            {
                button.Padding = Pad(tight ? 4 : 6, 5);
                button.Margin = Pad(w >= 400 ? 1 : 0, 0);
            }
            if (!modes) return;
            foreach (var option in new[] { stepMode, paragraphMode })
            {
                var group = (StackPanel)option.Content;
                group.Children[0].Visibility = w < 340 ? Visibility.Collapsed : Visibility.Visible;
                ((TextBlock)group.Children[1]).Margin = new Thickness(w < 340 ? 0 : 5, 0, 0, 0);
            }
        }
        h.SizeChanged += (_, _) => Fit();
        Fit();
    }
    void ToggleToolbar()
    {
        clean = !clean;
        Build();
    }

    void Footer(DockPanel root)
    {
        var foot = new DockPanel { Margin = new Thickness(mini ? 10 : 15, mini ? 6 : 10, 15, mini ? 6 : 10) };
        var footer = Surface(foot, false);
        Add(root, footer, Dock.Bottom);
        if (mini)
        {
            var previous = Paragraph ? "上一段" : "上一步";
            Add(foot, miniBack = ActionButton("left", previous, previous, () => MoveStep(-1)), Dock.Left);
            Add(foot, miniNext = Btn("下一步", () => MoveStep(1), true), Dock.Right);
            miniNext.FontSize = 12;
            miniNext.Padding = Pad(10, 5);
        }
        else
        {
            var add = ActionButton("plus", Drill ? "加子步骤" : Paragraph ? "添加段落" : IsMemo ? "添加待办" : "添加步骤",
                Drill ? "在当前主步骤下添加子步骤" : Paragraph ? "末尾新增一段" : "添加可勾选的步骤",
                () => { if (Paragraph) NewParagraph(); else AppendStep(); }, primary: true);
            Add(foot, add, Dock.Left);
            var create = ActionButton("new", "", IsMemo ? "新建备忘录  Ctrl+M" : "新建草稿  Ctrl+N",
                () => { if (IsMemo) NewMemo(); else NewNote(); });
            create.Margin = new Thickness(5, 0, 0, 0);
            Add(foot, create, Dock.Left);
            var compact = ActionButton("mini", "极简", "切换极简窗口", Mini);
            Add(foot, compact, Dock.Right);
            Add(foot, Divider(), Dock.Right);
            Add(foot, ActionButton("pass", "", "鼠标穿透  Alt+" + prefs.PassKey, Pass), Dock.Right);
            if (!IsMemo) Add(foot, ActionButton("star", "", note.Type == "模板" ? "从模板新建任务" : "收藏为模板", Collect), Dock.Right);
            if (clean) footer.Visibility = Visibility.Collapsed;
            void Fit()
            {
                ((StackPanel)compact.Content).Children[1].Visibility = Width < 365 ? Visibility.Collapsed : Visibility.Visible;
                status.Visibility = Width < 315 ? Visibility.Collapsed : Visibility.Visible;
                if (status.ToolTip is string message) Status(message);
            }
            foot.SizeChanged += (_, _) => Fit();
        }
        status = Txt("", mini ? 13 : 11.5, mini, Muted);
        if (!mini) Status(note.Type + (note.Blank ? " · 本地保存" : " · 已保存"));
        status.TextAlignment = TextAlignment.Center;
        foot.Children.Add(status);
    }
}
