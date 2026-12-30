namespace StepNote;

partial class PanelWindow
{
    // Vector artwork stays sharp at the same scale as the rest of the floating window.
    static UIElement Art(bool memo)
    {
        var art = new Canvas { Width = 138, Height = 100, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
        void Place(UIElement item, double x, double y)
        {
            Canvas.SetLeft(item, x);
            Canvas.SetTop(item, y);
            art.Children.Add(item);
        }
        Border Page(Brush fill, double angle) => new()
        {
            Width = 58, Height = 73, CornerRadius = new CornerRadius(9), Background = fill,
            RenderTransform = new RotateTransform(angle), RenderTransformOrigin = new Point(.5, .5)
        };
        var back = Page(Accent, -14);
        Place(back, 32, 14);
        var page = Page(Paper, 10);
        page.BorderThickness = new Thickness(1);
        page.BorderBrush = Tone("Outline");
        page.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 4, Direction = 70, Color = Color.FromRgb(54, 50, 42), Opacity = .15 };
        var lines = new StackPanel { Margin = new Thickness(10, 11, 6, 6) };
        page.Child = lines;
        lines.Children.Add(new Border { Background = Accent, CornerRadius = new CornerRadius(2), Height = 4, Width = 23, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 9) });
        for (int j = 0; j < 3; j++)
        {
            var row = Line();
            row.Margin = new Thickness(0, 0, 0, 5);
            if (!memo) row.Children.Add(new Border { Width = 8, Height = 8, Background = j == 0 ? Tint : Soft,
                CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 5, 0), Child = j == 0 ? DrawIcon("saved", Accent, 8) : null });
            row.Children.Add(new Border { Height = 3, Width = (memo ? 35 : 22) - (j == 2 ? 8 : 0), CornerRadius = new CornerRadius(2),
                Background = Tone("Outline"), Margin = Pad(0, 2.5) });
            lines.Children.Add(row);
        }
        Place(page, 48, 11);
        var badge = Rounded(DrawIcon(memo ? "new" : "saved", OnAccent, 21), Accent, 17);
        badge.BorderThickness = new Thickness(3);
        badge.BorderBrush = Paper;
        badge.Width = badge.Height = 33;
        Place(badge, 84, 60);
        foreach (var (x, y, size) in new[] { (10, 38, 11), (113, 18, 13), (120, 44, 6) })
            Place(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M6,0 Q7,5 12,6 Q7,7 6,12 Q5,7 0,6 Q5,5 6,0Z"),
                Width = size, Height = size, Stretch = Stretch.Fill, Fill = size == 13 ? Accent : Tone("Idle")
            }, x, y);
        return art;
    }

    void AddWelcome(Grid canvas)
    {
        var intro = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 37, 0, 0)
        };
        var art = Art(false);
        intro.Children.Add(art);
        var headline = Txt("粘贴教程，自动拆成步骤", 16, true);
        headline.HorizontalAlignment = HorizontalAlignment.Center;
        headline.Margin = new Thickness(0, 10, 0, 5);
        intro.Children.Add(headline);
        var detail = Txt("", 12, false, Muted);
        detail.MaxWidth = 245;
        detail.HorizontalAlignment = HorizontalAlignment.Center;
        intro.Children.Add(detail);

        Action refresh = () => { };
        var mode = AiDropdown("", () => new[] { "整理原文", "补全步骤" }, select =>
        {
            draftExpand = select == "补全步骤";
            refresh();
        });
        mode.Padding = Pad(9, 3);
        mode.FontSize = 12;
        mode.MinHeight = 26;
        mode.Margin = new Thickness(12, 0, 0, 0);
        mode.Foreground = Strong;
        var toggle = AiToggle("使用 AI 分步", UseAiForPaste, on =>
        {
            draftOptIn = on;
            refresh();
        }, out var check);
        check.ToolTip = "仅影响当前草稿。勾选后粘贴文字会发送给当前 AI 服务。";
        var choice = Line(toggle, mode);
        choice.HorizontalAlignment = HorizontalAlignment.Center;
        choice.Margin = new Thickness(0, 12, 0, 0);
        choice.Visibility = Ready ? Visibility.Visible : Visibility.Collapsed;
        intro.Children.Add(choice);

        var paste = ActionButton("paste", "粘贴", "从剪贴板粘贴  Ctrl+V",
            () => HandlePaste(editors.Values.FirstOrDefault(), Clipboard.GetDataObject), Strong);
        var hotkey = Txt("Ctrl + V", 11, true, Strong);
        hotkey.Margin = Pad(5, 1);
        var key = Rounded(hotkey, Paper, 4);
        key.Margin = new Thickness(8, 0, 0, 0);
        var pasteGroup = (StackPanel)paste.Content;
        pasteGroup.Children.Add(key);
        paste.Background = Tint;
        paste.Padding = Pad(10, 8);
        var ai = ActionButton("spark", "AI 设置", "AI 设置",
            () => { if (UseAiForPaste) OpenAnalysis(); else AiSettings(); }, Strong);
        ai.Background = Soft;
        ai.Padding = Pad(10, 8);
        ai.Margin = new Thickness(8, 0, 0, 0);
        var shortcuts = Line(paste, ai);
        shortcuts.Margin = new Thickness(0, 12, 0, 4);
        shortcuts.HorizontalAlignment = HorizontalAlignment.Center;
        intro.Children.Add(shortcuts);

        refresh = () =>
        {
            bool on = UseAiForPaste;
            mode.Content = (DraftExpand ? "补全步骤" : "整理原文") + "  ▾";
            mode.IsEnabled = on;
            mode.Opacity = on ? 1 : .52;
            mode.ToolTip = on ? "选择本次分析模式" : "勾选后可选择分析模式";
            detail.Text = on ? "粘贴文字将发送至 " + Ai.Active!.Name : Ready ? "本地分步 · 文字不会发送给 AI" : "支持文字、Markdown 和截图";
            detail.ToolTip = on ? Ai.Active!.Address : null;
            headline.Text = on ? "让 AI 帮你拆解步骤" : "粘贴教程，自动拆成步骤";
            ((TextBlock)pasteGroup.Children[1]).Text = on ? "粘贴并分析" : "粘贴";
            ((TextBlock)((StackPanel)ai.Content).Children[1]).Text = on ? "输入文字" : "AI 设置";
            ai.ToolTip = on ? "手动输入目标或教程" : "AI 设置";
            paste.ToolTip = on ? "粘贴文字并发送给当前服务  Ctrl+V" : "在本地粘贴  Ctrl+V";
            System.Windows.Automation.AutomationProperties.SetName(ai, (string)ai.ToolTip);
            System.Windows.Automation.AutomationProperties.SetName(paste, (string)paste.ToolTip);
        };
        refresh();
        var memo = Btn("写备忘录", NewMemo, false, "新建备忘录  Ctrl+M");
        memo.FontSize = 12;
        memo.HorizontalAlignment = HorizontalAlignment.Center;
        memo.Foreground = Muted;
        intro.Children.Add(memo);
        welcome = intro;
        canvas.Children.Add(intro);
        canvas.SizeChanged += (_, _) =>
        {
            var height = canvas.ActualHeight;
            double extra = Ready ? 40 : 0;
            intro.Visibility = note.Blank && note.Rows.Count == 1 ? Visibility.Visible : Visibility.Collapsed;
            art.Visibility = height >= 296 + extra ? Visibility.Visible : Visibility.Collapsed;
            memo.Visibility = height >= 202 + extra ? Visibility.Visible : Visibility.Collapsed;
            headline.Visibility = height >= 151 + extra ? Visibility.Visible : Visibility.Collapsed;
            detail.Visibility = height >= 125 + extra ? Visibility.Visible : Visibility.Collapsed;
            shortcuts.Visibility = height >= 92 + extra ? Visibility.Visible : Visibility.Collapsed;
            choice.Margin = new Thickness(0, height < 150 ? 0 : 12, 0, 0);
            key.Visibility = canvas.ActualWidth < 274 ? Visibility.Collapsed : Visibility.Visible;
        };
    }
}
