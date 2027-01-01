using System.Windows.Automation;
using System.Windows.Shapes;
namespace StepNote;

partial class PanelWindow
{
    static Brush Tone(string key) => (Brush)Application.Current.FindResource(key);
    static Style Look(string key) => (Style)Application.Current.FindResource(key);
    static readonly Brush Paper = Tone("Paper"), Chrome = Tone("Chrome"), Soft = Tone("Soft"),
        Ink = Tone("Ink"), Body = Tone("Body"), Muted = Tone("Muted"), Rule = Tone("Rule"),
        Accent = Tone("Accent"), Strong = Tone("Strong"), Tint = Tone("Tint"), Success = Tone("Success"),
        OnAccent = Tone("OnAccent");

    static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
    static Thickness Pad(double x, double y) => new(x, y, x, y);
    static TextBlock Txt(string text, double size = 13, bool bold = false, Brush? color = null) => new()
    {
        Text = text, FontSize = size, Foreground = color ?? Ink,
        FontWeight = bold ? FontWeights.Medium : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
    };
    static Button Btn(string text, Action fn, bool active = false, string hint = "")
    {
        var b = new Button { Content = text, Style = Look(active ? "Primary" : "Action") };
        if (hint != "")
        {
            b.ToolTip = hint;
            AutomationProperties.SetName(b, hint);
        }
        b.Click += (_, _) => fn();
        return b;
    }

    static UIElement DrawIcon(string key, Brush? color = null, double size = 18)
    {
        string path = key switch
        {
            "spark" => "M10 3Q11 11 19 12Q11 13 10 21Q9 13 1 12Q9 11 10 3Z M19 2V8 M16 5H22",
            "library" => "M5 3.5H19Q21 3.5 21 5.5V18.5Q21 20.5 19 20.5H5Q3 20.5 3 18.5V5.5Q3 3.5 5 3.5Z M9 4V20 M13 9H17 M13 13H16",
            "dock" => "M3 12H15M10 7L15 12 10 17M20 4V20",
            "bar" => "M5 4H19Q21 4 21 6V18Q21 20 19 20H5Q3 20 3 18V6Q3 4 5 4Z M3 14H21 M7 17H10",
            "pin" => "M8 3H16M9 3V9L5 13V15H19V13L15 9V3M12 15V22",
            "plus" => "M4 12H20M12 4V20",
            "new" => "M12 4H5Q3 4 3 6V19Q3 21 5 21H18Q20 21 20 19V12 M10 11L18 3Q19 2 20 3L21 4Q22 5 21 6L13 14 9 15Z M17 4L20 7",
            "step" => "M2.5 6L5 8.5 9 4M12 6H21M2.5 16L5 18.5 9 14M12 16H21",
            "text" => "M4 5H20 M4 10H16 M4 15H20 M4 20H13",
            "copy" => "M11 9H19Q21 9 21 11V19Q21 21 19 21H11Q9 21 9 19V11Q9 9 11 9Z M15 6V5Q15 3 13 3H5Q3 3 3 5V13Q3 15 5 15H6",
            "mini" => "M8 3V8H3 M16 3V8H21 M8 21V16H3 M16 21V16H21",
            "expand" => "M9 4H4V9 M15 4H20V9 M9 20H4V15 M15 20H20V15",
            "left" => "M15 5L8 12 15 19",
            "right" => "M9 5L16 12 9 19",
            "hide" => "M5 12H19",
            "close" => "M6 6L18 18M18 6L6 18",
            "memo" => "M6 3H18Q20 3 20 5V15L14 21H6Q4 21 4 19V5Q4 3 6 3Z M14 21V15H20 M8 8H16 M8 12H12",
            "terminal" => "M4 5L11 12 4 19M13 18H21",
            "pass" => "M4 3L20 11 13 13 11 20ZM15 15L21 21",
            "saved" => "M4 12L9 17 20 6",
            "search" => "M18 10.5 A7.5 7.5 0 1 1 3 10.5 A7.5 7.5 0 1 1 18 10.5 M16 16L21 21",
            "more" => "M4 12H4.1 M12 12H12.1 M20 12H20.1",
            "grip" => "M9 5H9.1 M15 5H15.1 M9 12H9.1 M15 12H15.1 M9 19H9.1 M15 19H15.1",
            "paste" => "M9 5H6Q4 5 4 7V19Q4 21 6 21H18Q20 21 20 19V7Q20 5 18 5H15 M10 3H14Q15 3 15 4V7H9V4Q9 3 10 3Z M9 12H15 M9 16H13",
            "star" => "M12 3L15 9 22 10 17 15 18 22 12 19 6 22 7 15 2 10 9 9Z",
            "calendar" => "M4 6.5H20Q21.5 6.5 21.5 8V19Q21.5 20.5 20 20.5H4Q2.5 20.5 2.5 19V8Q2.5 6.5 4 6.5Z M2.5 11H21.5 M8 3.5V8 M16 3.5V8 M7 15H9 M12 15H14",
            "clock" => "M12 3.5A8.5 8.5 0 1 1 11.99 3.5 M12 7.5V12L15 14",
            _ => throw new ArgumentException("Unknown icon", nameof(key))
        };
        var stroke = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(path), Stroke = color ?? Body, StrokeThickness = key is "more" or "grip" ? 3.5 : 1.8,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
        };
        var surface = new Canvas { Width = 24, Height = 24 };
        surface.Children.Add(stroke);
        return new Viewbox { Child = surface, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
    }

    static Button ActionButton(string key, string label, string name, Action action, Brush? tone = null, bool primary = false)
    {
        var b = Btn("", action, primary, name);
        var color = primary ? OnAccent : tone ?? Body;
        var group = Line(DrawIcon(key, color, label == "" ? 18 : 16));
        if (label != "")
        {
            var t = Txt(label, 12.5, primary, color);
            t.Margin = new Thickness(5, 0, 0, 0);
            group.Children.Add(t);
        }
        b.Padding = Pad(primary ? 11 : 6, primary ? 7 : 5);
        b.Content = group;
        return b;
    }
    static Button Segment(string icon, string label, bool selected, Action action, string hint)
    {
        var b = ActionButton(icon, label, hint, action, selected ? Strong : Muted);
        if (selected) b.Style = Look("Segment");
        b.Padding = Pad(8, 4);
        b.MinHeight = 26;
        return b;
    }
    static Border Segments(params Button[] buttons)
    {
        var frame = Rounded(Line(buttons), Soft, 10);
        frame.Padding = new Thickness(3);
        frame.VerticalAlignment = VerticalAlignment.Center;
        return frame;
    }
    static Border Divider() => new()
    {
        Height = 15, Width = 1, VerticalAlignment = VerticalAlignment.Center, Margin = Pad(5, 0), Background = Rule
    };
}
