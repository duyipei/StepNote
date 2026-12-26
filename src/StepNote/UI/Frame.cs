using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
namespace StepNote;
partial class PanelWindow
{
    static void ThinScroll(ScrollViewer viewer)
    {
        var style = new Style(typeof(ScrollBar));
        style.Setters.Add(new Setter(WidthProperty, 9d));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        viewer.Resources[typeof(ScrollBar)] = style;
        viewer.ApplyTemplate();
        if (viewer.Template.FindName("PART_VerticalScrollBar", viewer) is ScrollBar bar)
        {
            bar.MinWidth = 0; bar.Width = 8; bar.Background = Brushes.Transparent;
        }
    }
    void Sizes()
    {
        var m = new ContextMenu { PlacementTarget = shell, Placement = PlacementMode.MousePoint };
        void Preset(string label, double w, double h)
        {
            Item(m, label + $"     {w} × {h}", () =>
            {
                var a = SystemParameters.WorkArea;
                Width = Math.Min(w, a.Width); Height = Math.Min(h, a.Height);
                if (Left >= a.Left && Left < a.Right) Left = Math.Min(Left, a.Right - Width);
                if (Top >= a.Top && Top < a.Bottom) Top = Math.Min(Top, a.Bottom - Height);
            });
        }
        if (mini) { Preset("紧凑", 270, 190); Preset("默认", 340, 220); Preset("宽屏", 510, 260); }
        else { Preset("紧凑", 310, 340); Preset("默认", 386, 514); Preset("宽屏", 560, 630); }
        m.IsOpen = true;
    }
    void ResizeFrame()
    {
        if (edge) return;
        var host = new Grid(); var content = shell.Child; shell.Child = null; host.Children.Add(content); shell.Child = host;
        foreach (int x in new[] { -1, 0, 1 }) foreach (int y in new[] { -1, 0, 1 })
            {
                if (x == 0 && y == 0) continue;
                bool corner = x * y != 0;
                var thumb = new Thumb
                {
                    Width = x == 0 ? double.NaN : corner ? 18 : 7,
                    Height = y == 0 ? double.NaN : corner ? 18 : 7,
                    Margin = new Thickness(x == 0 ? 18 : 0, y == 0 ? 18 : 0, x == 0 ? 18 : 0, y == 0 ? 18 : 0),
                    HorizontalAlignment = x < 0 ? HorizontalAlignment.Left : x > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
                    VerticalAlignment = y < 0 ? VerticalAlignment.Top : y > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Stretch,
                    Cursor = x == 0 ? Cursors.SizeNS : y == 0 ? Cursors.SizeWE : x == y ? Cursors.SizeNWSE : Cursors.SizeNESW,
                    Focusable = false,
                    Tag = (x, y)
                };
                var panel = new FrameworkElementFactory(typeof(Grid));
                panel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
                if (x == 1 && y == 1)
                {
                    var grip = new FrameworkElementFactory(typeof(Path));
                    grip.SetValue(Path.DataProperty, Geometry.Parse("M 3,13 L 13,3 M 8,13 L 13,8"));
                    grip.SetValue(System.Windows.Shapes.Shape.StrokeProperty, Brush("#A39C91")); grip.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 1.5);
                    panel.AppendChild(grip);
                    thumb.ToolTip = "拖动四边或四角调整大小";
                }
                thumb.Template = new ControlTemplate(typeof(Thumb)) { VisualTree = panel };
                thumb.DragDelta += (_, e) =>
                {
                    if (passing || edge) return;
                    if (x != 0)
                    {
                        double size = Math.Max(MinWidth, Width + e.HorizontalChange * x);
                        if (x < 0) Left += Width - size;
                        Width = size;
                    }
                    if (y != 0)
                    {
                        double size = Math.Max(MinHeight, Height + e.VerticalChange * y);
                        if (y < 0) Top += Height - size;
                        Height = size;
                    }
                };
                host.Children.Add(thumb);
            }
    }
    static void CheckStyle(CheckBox cb)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1.3));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var check = new FrameworkElementFactory(typeof(Path)); check.SetValue(Path.DataProperty, Geometry.Parse("M 0,4 L 3.4,7.4 L 10,0"));
        check.SetValue(System.Windows.Shapes.Shape.StrokeProperty, Brushes.White); check.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 1.8);
        check.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); check.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        check.SetBinding(OpacityProperty, new System.Windows.Data.Binding("IsChecked") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent, Converter = new TickOpacity() });
        border.AppendChild(check);
        cb.Template = new ControlTemplate(typeof(CheckBox)) { VisualTree = border }; cb.Width = cb.Height = 17; cb.Cursor = Cursors.Hand;
        void Update() { cb.Background = cb.IsChecked == true ? Accent : Brushes.Transparent; cb.BorderBrush = cb.IsChecked == true ? Accent : Brush("#B9B3AA"); }
        cb.Checked += (_, _) => Update(); cb.Unchecked += (_, _) => Update(); Update();
    }
    class TickOpacity : System.Windows.Data.IValueConverter
    {
        public object Convert(object v, Type t, object p, System.Globalization.CultureInfo c) => v is true ? 1d : 0d;
        public object ConvertBack(object v, Type t, object p, System.Globalization.CultureInfo c) => throw new NotSupportedException();
    }
    void CheckResize(Action<bool, string> check)
    {
        var w = Width; var h = Height; var l = Left; var t = Top;
        var targets = ((Grid)shell.Child).Children.OfType<Thumb>().ToList();
        check(targets.Count == 8, "Eight handles");
        foreach (var thumb in targets)
        {
            var (x, y) = ((int, int))thumb.Tag;
            thumb.RaiseEvent(new DragDeltaEventArgs(10 * x, 10 * y) { RoutedEvent = Thumb.DragDeltaEvent });
            check(Math.Abs(Width - w - Math.Abs(x) * 10) < 1 && Math.Abs(Height - h - Math.Abs(y) * 10) < 1 && Math.Abs(Left - l - Math.Min(0, x) * 10) < 1 && Math.Abs(Top - t - Math.Min(0, y) * 10) < 1, $"Resize {x},{y}");
            Width = w; Height = h; Left = l; Top = t;
        }
    }
}





