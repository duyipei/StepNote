using System.Windows.Automation;
using System.Windows.Controls.Primitives;
namespace StepNote;

partial class PanelWindow
{
    sealed class AiSheet : Window
    {
        internal readonly StackPanel BodyPanel = new();
        internal readonly StackPanel Actions = Line();
        internal readonly TextBlock Message = Caption("");
        internal AiSheet(Window owner, string heading)
        {
            Owner = owner;
            Title = "StepNote · " + heading;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = owner.FontFamily;
            Language = owner.Language;
            UseLayoutRounding = true;
            Background = Brushes.Transparent;
            Width = Math.Min(408, SystemParameters.WorkArea.Width);
            MaxHeight = Math.Max(220, SystemParameters.WorkArea.Height - 24);
            SizeToContent = SizeToContent.Height;
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            var root = new DockPanel();
            var frame = Rounded(root, Paper, 16);
            frame.BorderBrush = Tone("Outline");
            frame.BorderThickness = new Thickness(1);
            Content = frame;
            var header = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(20, 15, 14, 14) };
            header.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
            Add(header, ActionButton("close", "", "关闭  Esc", Close), Dock.Right);
            var mark = Rounded(DrawIcon("spark", Strong, 18), Tint, 8);
            mark.Width = mark.Height = 30;
            mark.Margin = new Thickness(0, 0, 10, 0);
            Add(header, mark, Dock.Left);
            header.Children.Add(Txt(heading, 17, true));
            Add(root, header, Dock.Top);
            Add(root, new Border { Height = 1, Background = Rule }, Dock.Top);
            var bottom = new StackPanel { Margin = new Thickness(20, 13, 20, 14) };
            Message.Visibility = Visibility.Collapsed;
            Message.Margin = new Thickness(0, 0, 0, 10);
            bottom.Children.Add(Message);
            Actions.HorizontalAlignment = HorizontalAlignment.Right;
            bottom.Children.Add(Actions);
            Add(root, Surface(bottom, false), Dock.Bottom);
            BodyPanel.Margin = new Thickness(20, 16, 20, 18);
            var view = new ScrollViewer { Content = BodyPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            ThinScroll(view);
            root.Children.Add(view);
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
            Loaded += (_, _) => FitScreen();
            SizeChanged += (_, _) => { if (IsLoaded) FitScreen(); };
        }
        void FitScreen()
        {
            var area = SystemParameters.WorkArea;
            if (double.IsFinite(Left) && Left >= area.Left - ActualWidth && Left <= area.Right)
                Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - ActualWidth));
            if (double.IsFinite(Top) && Top >= area.Top - ActualHeight && Top <= area.Bottom)
                Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - ActualHeight));
        }
        internal void AddBody(FrameworkElement item, double gap = 0)
        {
            item.Margin = new Thickness(0, gap, 0, 0);
            BodyPanel.Children.Add(item);
        }
        internal void Say(string text, bool error = false)
        {
            Message.Text = text;
            Message.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Message.Foreground = error ? Tone("Danger") : Strong;
        }
        internal Button ActionKey(string label, Action onClick, bool primary = false)
        {
            var b = Btn(label, onClick, primary);
            b.MinHeight = 33;
            b.Margin = new Thickness(7, 0, 0, 0);
            Actions.Children.Add(b);
            return b;
        }
    }

    static TextBlock Caption(string text, Brush? color = null, double size = 12)
    {
        var t = Txt(text, size, false, color ?? Muted);
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.None;
        return t;
    }

    static Border Well(UIElement item, double x = 11, double y = 8)
    {
        var frame = Rounded(item, Chrome, 9);
        frame.Padding = Pad(x, y);
        frame.BorderThickness = new Thickness(1);
        frame.BorderBrush = Rule;
        frame.IsKeyboardFocusWithinChanged += (_, _) => frame.BorderBrush = frame.IsKeyboardFocusWithin ? Accent : Rule;
        return frame;
    }

    static TextBox AiField(string name, string value = "", double height = 0)
    {
        var t = new TextBox
        {
            Text = value, Foreground = Ink, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            CaretBrush = Accent, SelectionBrush = Accent, VerticalContentAlignment = height == 0 ? VerticalAlignment.Center : VerticalAlignment.Top,
            FontSize = 13, TextWrapping = height == 0 ? TextWrapping.NoWrap : TextWrapping.Wrap,
            AcceptsReturn = height > 0, VerticalScrollBarVisibility = height == 0 ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            Height = height == 0 ? 22 : height, MaxLength = height == 0 ? 512 : 0
        };
        if (height > 0) t.Resources[typeof(ScrollBar)] = Look("SlimBar");
        AutomationProperties.SetName(t, name);
        return t;
    }

    static Button AiDropdown(string value, Func<IEnumerable<string>> choices, Action<string> select)
    {
        var button = Btn(value, () => { });
        button.Background = Soft;
        button.Padding = Pad(11, 7);
        button.Click += (_, _) =>
        {
            var menu = Popup(button);
            menu.Placement = PlacementMode.Bottom;
            menu.MinWidth = button.ActualWidth;
            foreach (var option in choices()) Item(menu, option, () => select(option));
            menu.IsOpen = true;
        };
        return button;
    }

    static DockPanel AiToggle(string label, bool value, Action<bool> changed, out CheckBox box)
    {
        var check = new CheckBox { IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
        CheckStyle(check);
        AutomationProperties.SetName(check, label);
        check.Checked += (_, _) => changed(true);
        check.Unchecked += (_, _) => changed(false);
        var row = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.Hand };
        Add(row, check, Dock.Left);
        var name = Caption(label, Ink, 13);
        name.Margin = new Thickness(7, 0, 0, 0);
        row.Children.Add(name);
        row.MouseLeftButtonUp += (_, e) =>
        {
            if (check.IsMouseOver) return;
            check.IsChecked = !check.IsChecked;
            e.Handled = true;
        };
        box = check;
        return row;
    }

    static FrameworkElement AiMode(bool expand, Action<bool> select)
    {
        var panel = new UniformGrid { Columns = 2, Rows = 1 };
        var tip = Caption("");
        void Update(bool more)
        {
            for (int i = 0; i < 2; i++)
            {
                var b = (Button)panel.Children[i];
                bool picked = (i == 1) == more;
                b.Style = Look(picked ? "Segment" : "Action");
                b.MinHeight = 32;
            }
            tip.Text = more ? "根据目标补充必要的操作，结果可能包含原文没有的步骤。" : "只拆分、整理已有内容，保留原文中的操作和顺序。";
        }
        panel.Children.Add(Btn("整理原文", () => { Update(false); select(false); }));
        panel.Children.Add(Btn("补全步骤", () => { Update(true); select(true); }));
        var border = Rounded(panel, Soft);
        border.Padding = new Thickness(3);
        Update(expand);
        tip.Margin = new Thickness(1, 6, 0, 0);
        return new StackPanel { Children = { border, tip } };
    }
}
