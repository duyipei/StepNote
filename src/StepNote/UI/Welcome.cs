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
        var detail = Txt("支持文字、Markdown 和截图", 12, false, Muted);
        detail.HorizontalAlignment = HorizontalAlignment.Center;
        intro.Children.Add(detail);
        var paste = ActionButton("paste", "粘贴", "从剪贴板粘贴  Ctrl+V",
            () => HandlePaste(editors.Values.FirstOrDefault(), Clipboard.GetDataObject), Strong);
        var hotkey = Txt("Ctrl + V", 11, true, Strong);
        hotkey.Margin = Pad(5, 1);
        var key = Rounded(hotkey, Paper, 4);
        key.Margin = new Thickness(9, 0, 0, 0);
        ((StackPanel)paste.Content).Children.Add(key);
        paste.Background = Tint;
        paste.Padding = Pad(12, 8);
        paste.HorizontalAlignment = HorizontalAlignment.Center;
        paste.Margin = new Thickness(0, 15, 0, 4);
        intro.Children.Add(paste);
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
            intro.Visibility = note.Blank && note.Rows.Count == 1 && height > 157 ? Visibility.Visible : Visibility.Collapsed;
            art.Visibility = height >= 288 ? Visibility.Visible : Visibility.Collapsed;
            memo.Visibility = height >= 204 ? Visibility.Visible : Visibility.Collapsed;
        };
    }
}
