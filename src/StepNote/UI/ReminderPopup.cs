using System.Windows.Controls.Primitives;
namespace StepNote;

/// <summary>
/// The reminder popup. A tray balloon needs the user to be idle and a notification-center banner
/// needs a registered app identity, and either can silently not appear. This window is drawn by
/// StepNote itself and shown topmost, so a deadline that comes due is always visible.
/// </summary>
static class ReminderPopup
{
    static Window? open;

    /// <summary>The popup currently on screen, for the UI tests.</summary>
    internal static Window? OpenForTest => open;

    /// <summary>Shows one reminder bottom-right of the working area.</summary>
    public static void Show(string title, string body, Action acknowledge, Action openNote)
    {
        var app = Application.Current;
        if (app == null) return;
        if (app.Dispatcher.CheckAccess()) Open(title, body, acknowledge, openNote);
        else app.Dispatcher.BeginInvoke(new Action(() => Open(title, body, acknowledge, openNote)));
    }

    /// <summary>Closes any popup that is still up (used when the app exits).</summary>
    public static void CloseAll()
    {
        var app = Application.Current;
        if (app?.Dispatcher.CheckAccess() == true) open?.Close();
        else app?.Dispatcher.BeginInvoke(new Action(() => open?.Close()));
    }

    static void Open(string title, string body, Action acknowledge, Action openNote)
    {
        open?.Close();
        var paper = (Brush)Application.Current.FindResource("Paper");
        var ink = (Brush)Application.Current.FindResource("Ink");
        var bodyBrush = (Brush)Application.Current.FindResource("Body");
        var muted = (Brush)Application.Current.FindResource("Muted");
        var rule = (Brush)Application.Current.FindResource("Rule");
        var accent = (Brush)Application.Current.FindResource("Accent");
        var onAccent = (Brush)Application.Current.FindResource("OnAccent");
        var soft = (Brush)Application.Current.FindResource("Soft");

        var window = new Window
        {
            Title = "StepNote · 提醒",
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = true,
            Topmost = true,
            ShowActivated = true,
            SizeToContent = SizeToContent.Height,
            Width = 360,
            FontFamily = (FontFamily)Application.Current.FindResource("InterfaceFont"),
            FontSize = 14,
            Foreground = ink
        };

        var stack = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };
        var head = new DockPanel();
        var mark = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(7), Background = accent,
            Child = new TextBlock
            {
                Text = "!", Foreground = onAccent, FontWeight = FontWeights.Bold, FontSize = 15,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            },
            Margin = new Thickness(0, 0, 10, 0)
        };
        head.Children.Add(mark);
        var heading = new TextBlock
        {
            Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = ink,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
        };
        head.Children.Add(heading);
        stack.Children.Add(head);

        var detail = new TextBlock
        {
            Text = body, FontSize = 13, Foreground = bodyBrush, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 0)
        };
        stack.Children.Add(detail);

        var hint = new TextBlock
        {
            Text = "到点提醒 · 由 StepNote 显示", FontSize = 11.5, Foreground = muted,
            Margin = new Thickness(0, 8, 0, 0)
        };
        stack.Children.Add(hint);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var dismiss = MakeButton("知道了", soft, ink, () => { acknowledge(); window.Close(); });
        dismiss.Margin = new Thickness(0, 0, 8, 0);
        buttons.Children.Add(dismiss);
        var go = MakeButton("打开笔记", accent, onAccent, () => { acknowledge(); window.Close(); openNote(); });
        buttons.Children.Add(go);
        stack.Children.Add(buttons);

        var surface = new Border
        {
            Child = stack,
            Background = paper,
            BorderBrush = rule,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 24, ShadowDepth = 3, Direction = 270, Color = Colors.Black, Opacity = 0.22
            }
        };
        window.Content = new Border { Padding = new Thickness(12), Child = surface };

        System.Windows.Automation.AutomationProperties.SetName(window, "提醒：" + title);
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Escape or Key.Enter) { e.Handled = true; acknowledge(); window.Close(); }
        };
        window.Loaded += (_, _) => Place(window);
        window.Closed += (_, _) => { if (open == window) open = null; };

        open = window;
        window.Show();
        window.Activate();
        Trace($"popup shown '{title}' {body}");
    }

    static void Trace(string message) => ReminderLog.Write(message);

    /// <summary>
    /// Right side of the work area, above the taskbar. The tray balloons appear bottom-right, so the
    /// popup sits a little higher to stay clear of them.
    /// </summary>
    static void Place(Window window)
    {
        var corner = Placement(SystemParameters.WorkArea, window.ActualWidth > 0 ? window.ActualWidth : window.Width,
            window.ActualHeight > 0 ? window.ActualHeight : 140);
        window.Left = corner.X;
        window.Top = corner.Y;
    }

    /// <summary>The popup position for a work area and popup size (pure, so the maths is testable).</summary>
    public static Point Placement(Rect area, double width, double height)
    {
        double left = Math.Max(area.Left, area.Right - width - 18);
        double top = Math.Max(area.Top, area.Bottom - height - 96);
        return new Point(left, top);
    }

    static Button MakeButton(string text, Brush background, Brush foreground, Action click)
    {
        var button = new Button
        {
            Content = text,
            Background = background,
            Foreground = foreground,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(14, 7, 14, 7),
            FontSize = 13,
            Cursor = Cursors.Hand,
            Template = ButtonTemplate(background)
        };
        button.Click += (_, _) => click();
        return button;
    }

    static ControlTemplate ButtonTemplate(Brush background)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.BackgroundProperty, background);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        return new ControlTemplate(typeof(Button)) { VisualTree = border };
    }
}
