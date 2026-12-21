namespace StepNote;
partial class PanelWindow
{
    static readonly Brush Chrome = Brush("#F9F8F5"), Soft = Brush("#F1EFEA");
    static UIElement DrawIcon(string key, Brush? color = null, double size = 17)
    {
        string path = key switch
        {
            "library" => "M3 4H21V20H3ZM9 4V20M13 9H17M13 13H16",
            "dock" => "M4 12H16M11 7L16 12 11 17M20 4V20",
            "bar" => "M3 4H21V20H3ZM3 14H21M7 17H10",
            "pin" => "M8 3H16L15 6V10L19 14V15H5V14L9 10V6ZM12 15V22",
            "plus" => "M5 12H19M12 5V19",
            "step" => "M3 6L5 8 9 4M12 6H21M3 16L5 18 9 14M12 16H21",
            "copy" => "M9 9H20V21H9ZM15 6V3H4V15H6",
            "mini" => "M3 4H21V20H3ZM12 12H18V17H12Z",
            "left" => "M15 5L8 12 15 19",
            "right" => "M9 5L16 12 9 19",
            "hide" => "M5 12H19",
            "memo" => "M4 3H20V16L15 21H4ZM15 21V16H20M8 8H16M8 12H13",
            "terminal" => "M4 5L11 12 4 19M13 18H21",
            "pass" => "M4 3L20 11 13 13 11 20ZM15 15L21 21",
            "saved" => "M4 12L9 17 20 6",
            _ => "M12 3L15 9 22 10 17 15 18 22 12 19 6 22 7 15 2 10 9 9Z"
        };
        var stroke = new System.Windows.Shapes.Path { Data = Geometry.Parse(path), Stroke = color ?? Ink, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        var surface = new Canvas { Width = 24, Height = 24 }; surface.Children.Add(stroke);
        return new Viewbox { Child = surface, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
    }
    static Button ActionButton(string key, string label, string name, Action action, Brush? tone = null)
    {
        var b = Btn("", action, false, name);
        b.Padding = Pad(6, 4); b.Margin = Pad(1, 0); b.MinHeight = 28;
        var group = Line(DrawIcon(key, tone));
        if (label.Length > 0)
        {
            var t = Txt(label, 12); t.Foreground = tone ?? Ink; t.Margin = new Thickness(4, 0, 0, 0); group.Children.Add(t);
        }
        b.Content = group; System.Windows.Automation.AutomationProperties.SetName(b, name); return b;
    }
    static Border Divider() => new() { Height = 14, Width = 1, VerticalAlignment = VerticalAlignment.Center, Margin = Pad(5, 0), Background = Brush("#DAD7D0") };
    static Border Surface(UIElement child, bool top)
    {
        return new Border { Child = child, Background = Chrome, BorderBrush = Rule, BorderThickness = new Thickness(0, top ? 0 : 1, 0, top ? 1 : 0), CornerRadius = top ? new CornerRadius(13, 13, 0, 0) : new CornerRadius(0, 0, 13, 13) };
    }
    void Header(DockPanel root)
    {
        var h = new DockPanel { Margin = new Thickness(9, 7, 8, 7), Background = Brushes.Transparent };
        Add(root, Surface(h, true), Dock.Top);
        h.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed && !passing) DragMove(); };
        var right = Line();
        if (mini) right.Children.Add(ActionButton("mini", "", "展开全文", Mini));
        if (!mini && !library) right.Children.Add(ActionButton("bar", clean ? "显示栏" : "工具栏", clean ? "显示底部工具栏" : "隐藏底部工具栏", () => { clean = !clean; Build(); }));
        right.Children.Add(ActionButton("dock", "贴边", "收纳到屏幕右侧", DockEdge));
        right.Children.Add(Divider());
        right.Children.Add(ActionButton("pin", "", prefs.Pin ? "取消置顶" : "始终置顶", () => { prefs.Pin = !prefs.Pin; Topmost = prefs.Pin; Dirty(false); Build(); }, prefs.Pin ? Accent : Muted));
        right.Children.Add(ToolIcon("\uE712", "更多操作", () => More(h)));
        right.Children.Add(ActionButton("hide", "", "隐藏  Alt+" + prefs.ShowKey, () => { Flush(); Hide(); }));
        Add(h, right, Dock.Right);
        Add(h, ActionButton(library ? "left" : "library", "", library ? "返回编辑" : "目录  Ctrl+O", Library), Dock.Left);
        if (!library && !mini && !IsMemo) { h.LastChildFill = false; Add(h, ModeSwitch(), Dock.Left); }
        else { var title = Txt(mini ? note.Label : library ? "目录" : "备忘录", 13, true); title.Margin = Pad(5, 0); h.Children.Add(title); }
        h.SizeChanged += (_, _) =>
        {
            bool narrow = ActualWidth < 380;
            foreach (var button in right.Children.OfType<Button>())
            {
                button.Padding = Pad(narrow ? 4 : 5, 4); button.Margin = Pad(narrow ? 0 : 1, 0);
                if (button.Content is StackPanel group && group.Children.Count == 2)
                    group.Children[1].Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
            }
        };
    }
}

