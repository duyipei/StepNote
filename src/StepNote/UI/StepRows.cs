namespace StepNote;

partial class PanelWindow
{
    // Keep one real editor per part. The background follows the measured rows, even after
    // a wrap, a Markdown preview or a resize changes the height of the current step.
    sealed class StepRows : StackPanel
    {
        Part? selected;
        readonly Brush focus = Tint;
        readonly Pen connector = new(Rule, 1.4);
        readonly Pen completed = new(Tone("Idle"), 1.4);
        readonly Brush idle = Tone("Idle");
        public void SelectStep(Part? step)
        {
            selected = step;
            foreach (var panel in Children.OfType<DockPanel>())
            {
                if (panel.Children.OfType<CheckBox>().FirstOrDefault() is CheckBox check)
                    check.Foreground = panel.Tag == selected ? Accent : idle;
            }
            InvalidateVisual();
        }

        protected override Size ArrangeOverride(Size size)
        {
            var result = base.ArrangeOverride(size);
            InvalidateVisual();
            return result;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (selected == null || ActualWidth < 4) return;
            Point? previous = null;
            bool done = false, inside = false;
            double top = 0, bottom = 0, left = 0;
            var links = new List<(Point a, Point b, Pen pen)>();
            foreach (var row in Children.OfType<DockPanel>())
            {
                if (row.Tag is not Part part) continue;
                var pos = row.TranslatePoint(new Point(), this);
                if (part.Step)
                {
                    inside = part == selected;
                    if (inside) { top = Math.Max(1, pos.Y - 6); left = Math.Max(1, pos.X - 8); }
                    if (row.Children.OfType<CheckBox>().FirstOrDefault() is CheckBox box)
                    {
                        var center = box.TranslatePoint(new Point(box.ActualWidth / 2, box.ActualHeight / 2), this);
                        if (previous is Point p && Math.Abs(center.X - p.X) < 1 && center.Y - p.Y > 28)
                            links.Add((new Point(p.X, p.Y + 13), new Point(center.X, center.Y - 13), done ? completed : connector));
                        previous = center;
                        done = part.Done;
                    }
                }
                else if (part.Kind is "code" or "image") previous = null;
                if (inside) bottom = Math.Min(ActualHeight - 1, pos.Y + row.ActualHeight + 6);
            }
            if (bottom > top && ActualWidth > left + 1)
                dc.DrawRoundedRectangle(focus, null, new Rect(left, top, ActualWidth - left - 1, bottom - top), 11, 11);
            foreach (var link in links) dc.DrawLine(link.pen, link.a, link.b);
        }
    }
}
