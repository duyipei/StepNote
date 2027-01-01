using System.Windows.Controls.Primitives;
using System.Windows.Threading;
namespace StepNote;
partial class PanelWindow
{
    Note note;
    Part? drillParent;
    bool Drill => drillParent != null && !library && !mini && !Paragraph && !IsMemo;
    bool IsMemo => note.Type == "备忘录";
    bool changing, library;
    Border shell = new(), paper = new();
    TextBlock passInfo = new(), status = new(), counter = new();
    DockPanel countLine = new();
    ProgressBar progress = new();
    UniformGrid milestones = new();
    TextBlock titleHint = new();
    Border dueChip = new();
    TextBlock dueChipText = new();
    readonly Dictionary<Part, TextBlock> stepDueText = new();
    readonly List<Border> stepDueChips = new();
    ScrollViewer scroll = new();
    FrameworkElement? welcome;
    StepRows rows = new();
    TextBox title = new();
    static StackPanel Line(params UIElement[] controls) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var c in controls) s.Children.Add(c); return s; }
    static void Add(DockPanel p, UIElement item, Dock side) { DockPanel.SetDock(item, side); p.Children.Add(item); }
    static Border Rounded(UIElement c, Brush color, double r = 10) => new() { Child = c, Background = color, CornerRadius = new CornerRadius(r) };
    void Build()
    {
        CancelAi();
        StartDueTicker();
        if (!Paragraph && !IsMemo && note.Blank && note.Rows.Count == 1) note.Rows[0].Kind = "step";
        changing = true;
        MinWidth = edge ? 0 : mini ? 254 : 288; MinHeight = edge ? 0 : mini ? 175 : 276;
        shell = new() { BorderThickness = new Thickness(1), Margin = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(0) };
        Content = shell;
        if (edge)
        {
            shell.CornerRadius = new CornerRadius(13);
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var edgeInk = prefs.Theme == "D" ? Ink : Paper;
            var icon = Rounded(DrawIcon(IsMemo ? "memo" : "step", OnAccent, 18), Accent, 8);
            icon.Width = icon.Height = 28;
            content.Children.Add(icon);
            if (note.Total > 0)
            {
                var count = Txt(note.Count.ToString(), 16, true, edgeInk);
                count.Margin = new Thickness(0, 6, 0, 2);
                count.HorizontalAlignment = HorizontalAlignment.Center;
                content.Children.Add(count);
                content.Children.Add(new Border { Height = 1, Background = Body, Width = 18 });
                var total = Txt(note.Total.ToString(), 12, true, edgeInk);
                total.HorizontalAlignment = HorizontalAlignment.Center;
                content.Children.Add(total);
            }
            var edgeBar = Rounded(content, prefs.Theme == "D" ? Paper : Ink, 12);
            edgeBar.Cursor = Cursors.SizeAll;
            edgeBar.ToolTip = "点击展开 · 拖动调整位置";
            edgeBar.PreviewMouseLeftButtonDown += (_, e) => { if (e.ChangedButton == MouseButton.Left) BeginEdgeDrag(e); };
            edgeBar.PreviewMouseLeftButtonUp += (_, e) => { if (edgeDragTimer != null) { EndEdgeDrag(); e.Handled = true; } };
            edgeBar.MouseMove += (_, e) => { if (edgeDragTimer != null && e.LeftButton == MouseButtonState.Released) EndEdgeDrag(); };
            shell.Child = edgeBar;
            changing = false; Visuals(); return;
        }
        var root = new DockPanel(); shell.Child = root;
        Header(root);
        passInfo = Txt("鼠标穿透中     Alt + " + prefs.PassKey + "  恢复操作", 13, true);
        passInfo.TextAlignment = TextAlignment.Center; passInfo.Background = Tint; passInfo.Foreground = Strong; passInfo.Padding = Pad(2, 5);
        Add(root, passInfo, Dock.Top);
        if (library) { LibraryPanel(root); ResizeFrame(); changing = false; Visuals(); return; }
        aiStrip = new Border { Background = Tint, Padding = Pad(12, 6), Visibility = Visibility.Collapsed };
        Add(root, aiStrip, Dock.Top);
        Footer(root);
        var inside = new DockPanel { Margin = mini ? new Thickness(6, 5, 6, 4) : new Thickness(11, 13, 11, 7) };
        paper = Rounded(inside, Brushes.Transparent);
        root.Children.Add(paper);
        if (!mini) TitleBar(inside);
        if (Drill)
        {
            var bar = new DockPanel();
            Add(bar, ActionButton("left", "返回", "返回主列表  Esc", () => LeaveDrill(), Strong), Dock.Left);
            var dueButton = ActionButton("clock", "", "设置截止日期", () => { }, Muted);
            dueButton.Click += (_, _) => DueMenu(dueButton, note);
            Add(bar, dueButton, Dock.Right);
            bar.Children.Add(Txt(drillParent!.Text.Trim() is { Length: > 0 } name ? name : "未命名步骤", 12, true, Body));
            var crumb = Rounded(bar, Soft, 8);
            crumb.Margin = new Thickness(9, 2, 9, 4);
            Add(inside, crumb, Dock.Top);
        }
        countLine = new DockPanel { Margin = new Thickness(10, 3, 10, 7) };
        Add(inside, countLine, Dock.Top);
        counter = Txt("", 12, false, Muted);
        Add(countLine, counter, Dock.Right);
        // The deadline sits on the progress line, under the title, so the title itself stays
        // exactly as it was and a long title never has to compete with the chip.
        dueChipText = Txt("", 11.5, true, Strong);
        dueChipText.Margin = new Thickness(0);
        dueChip = Rounded(Line(DrawIcon("calendar", Body, 12), Spaced(dueChipText, 4)), Soft, 6);
        dueChip.Padding = new Thickness(6, 0, 6, 0);
        dueChip.Margin = new Thickness(0, 0, 8, 0);
        dueChip.VerticalAlignment = VerticalAlignment.Center;
        dueChip.Cursor = Cursors.Hand;
        dueChip.MouseLeftButtonUp += (_, e) => { e.Handled = true; DueMenu(dueChip, note); };
        Add(countLine, dueChip, Dock.Left);
        // The first open never passes through UpdateCount, so the chip starts from the note's
        // current deadline instead of lingering from the previous build.
        RefreshDue();
        progress = new()
        {
            Minimum = 0, Style = Look("Progress"), Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        milestones = new UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 12, 0) };
        var meter = new Grid();
        meter.Children.Add(progress);
        meter.Children.Add(milestones);
        countLine.Children.Add(meter);
        AddNavigation(inside);
        scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false };
        ThinScroll(scroll); rows = new(); scroll.Content = rows;
        var canvas = new Grid(); inside.Children.Add(canvas); canvas.Children.Add(scroll);
        welcome = null;
        if (note.Blank && !mini && !IsMemo && !Paragraph) AddWelcome(canvas);
        canvas.MouseLeftButtonDown += (_, e) => { if (e.OriginalSource == canvas || e.OriginalSource is ScrollViewer || e.OriginalSource is ScrollContentPresenter) editors.Values.LastOrDefault()?.Focus(); };
        scroll.ScrollChanged += (_, e) => { if (!mini && !changing && e.VerticalChange != 0) { note.Offset = scroll.VerticalOffset; Dirty(false); } };
        ResizeFrame();
        changing = false; Visuals();
        Render();
    }
    /// <summary>Title editor with its resting label, plus the step navigator on the right.</summary>
    void TitleBar(DockPanel inside)
    {
        var top = new DockPanel { Margin = new Thickness(6, 0, 9, 5) };
        Add(inside, top, Dock.Top);
        navigator = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 0, 0, 0) };
        Add(top, navigator, Dock.Right);
        title = new()
        {
            Text = note.Title, FontSize = 21, VerticalContentAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(0), Foreground = Ink, Background = Brushes.Transparent,
            CaretBrush = Accent, SelectionBrush = Accent, Padding = Pad(2, 2), MaxLength = 120, ToolTip = "输入标题，留空自动取首行"
        };
        System.Windows.Automation.AutomationProperties.SetName(title, "标题");
        var grid = new Grid { MinHeight = 34 };
        grid.Children.Add(title);
        titleHint = Txt("", 21, true);
        foreach (var heading in new FrameworkElement[] { title, titleHint })
        {
            heading.SetResourceReference(FontFamilyProperty, "ReadingFont");
            heading.SetResourceReference(FontWeightProperty, "TitleWeight");
        }
        titleHint.Margin = Pad(4, 0);
        titleHint.IsHitTestVisible = false;
        grid.Children.Add(titleHint);
        title.TextChanged += (_, _) => { note.Title = title.Text; Dirty(); UpdateCount(); };
        title.GotFocus += (_, _) => RefreshTitle();
        title.LostFocus += (_, _) => RefreshTitle();
        title.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            var first = editors.FirstOrDefault(pair => pair.Key.Kind != "code").Value;
            if (first != null) { EditText(first); first.Focus(); }
            e.Handled = true;
        };
        RefreshTitle();
        top.Children.Add(grid);
    }
    static TextBlock Spaced(TextBlock text, double left)
    {
        text.Margin = new Thickness(left, 0, 0, 0);
        return text;
    }

    void RefreshTitle()
    {
        if (mini || library) return;
        // TextBox clips long strings. Use a trimmed label at rest, keeping the real editor
        // hit-testable so a single click still places the caret at the intended position.
        title.Opacity = title.IsFocused ? 1 : 0;
        titleHint.Visibility = title.IsFocused ? Visibility.Hidden : Visibility.Visible;
        if (title.IsFocused) return;
        var blank = note.Blank;
        var label = note.Label.Split('\n')[0].Trim();
        titleHint.Text = blank ? IsMemo ? "备忘录标题" : Paragraph ? "段落标题" : "步骤标题" : label;
        titleHint.Foreground = blank ? Muted : Ink;
        title.ToolTip = blank ? "输入标题，留空自动取首行" : label;
    }

    void UpdateCount()
    {
        if (welcome != null && (!note.Blank || note.Rows.Count != 1)) welcome.Visibility = Visibility.Collapsed;
        RefreshTitle();
        if (Drill)
        {
            var range = DrillChildRange();
            var group = range.start >= 0 ? note.Rows.GetRange(range.start, range.end - range.start) : new List<Part>();
            note.ChildIndex = group.Count == 0 ? 0 : Math.Clamp(group.FindIndex(x => x == note.Rows.ElementAtOrDefault(note.Index)), 0, group.Count - 1);
        }
        var total = Drill ? ChildCount(drillParent!) : note.Total;
        var count = Drill ? DoneChildCount(drillParent!) : note.Count;
        countLine.Visibility = Paragraph || mini || total == 0 || note.Blank ? Visibility.Collapsed : Visibility.Visible;
        progress.Maximum = Math.Max(1, total);
        progress.Value = count;
        progress.Foreground = count == total ? Success : Accent;
        counter.Foreground = count == total ? Success : Muted;
        RefreshMilestones(total);
        counter.Text = Drill ? $"子步骤 {count}/{total}" : total == 0 ? "自由笔记" : $"已完成 {count}/{total}";
        RefreshDue();
        RefreshNavigation();
    }
    void Status(string message)
    {
        status.ToolTip = message;
        status.Text = !mini && Width < 365 && message.StartsWith(note.Type + " · ")
            ? message[(note.Type.Length + 3)..] : message;
    }
    void Shape(double w, double h, double x, double y)
    {
        changing = true; MinWidth = MinHeight = 0; Width = w; Height = h; Left = x; Top = y; changing = false; Build();
    }
    void Mini()
    {
        if (Drill) LeaveDrill(false);
        if (library) library = false;
        mini = !mini; var a = SystemParameters.WorkArea;
        if (mini)
        {
            if (!Paragraph && note.Rows.ElementAtOrDefault(note.Index)?.Step != true) note.Index = Math.Max(0, note.Rows.FindIndex(x => x.TopStep && !x.Done));
            Shape(Math.Min(a.Width, prefs.MiniWidth), Math.Min(a.Height, prefs.MiniHeight), Left, Top);
        }
        else { Shape(normal.Width, normal.Height, normal.X, normal.Y); if (!Paragraph && note.Total > 0) { var target = scroll; Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (target == scroll && !edge && !mini && !library && note.Index < rows.Children.Count) NavigateTo(note.Index); })); } }
    }
    Rect beforeEdge;
    void DockEdge()
    {
        if (!edge)
        {
            beforeEdge = new(Left, Top, Width, Height);
            edge = true; var a = SystemParameters.WorkArea;
            Shape(53, 125, a.Right - 53, Math.Clamp(Top, a.Top, a.Bottom - 125));
        }
        else
        {
            edge = false;
            var a = SystemParameters.WorkArea;
            Shape(beforeEdge.Width, beforeEdge.Height,
                Math.Clamp(beforeEdge.X, a.Left, Math.Max(a.Left, a.Right - beforeEdge.Width)),
                Math.Clamp(beforeEdge.Y, a.Top, Math.Max(a.Top, a.Bottom - beforeEdge.Height)));
        }
    }
    void BeginEdgeDrag(System.Windows.Input.MouseButtonEventArgs e)
    {
        if (edgeDragTimer != null) return;
        var src = (UIElement)e.OriginalSource;
        if (passing || e.LeftButton != MouseButtonState.Pressed) return;
        e.Handled = true;
        if (!Native.GetCursorPos(out var p)) return;
        edgeDragStartX = p.X; edgeDragStartY = p.Y; edgeDragLeft = Left; edgeDragTop = Top;
        edgeDragTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(12) };
        var timer = edgeDragTimer; edgeDragMoved = false; edgeDragSource = src;
        timer.Tick += (_, _) =>
        {
            if (!Native.GetCursorPos(out var q)) return;
            var dx = q.X - edgeDragStartX; var dy = q.Y - edgeDragStartY;
            if (!edgeDragMoved && Math.Abs(dx) < 5 && Math.Abs(dy) < 5) return;
            edgeDragMoved = true;
            var a = SystemParameters.WorkArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            Left = Math.Clamp(edgeDragLeft + dx / dpi.DpiScaleX, a.Left, Math.Max(a.Left, a.Right - Width));
            Top = Math.Clamp(edgeDragTop + dy / dpi.DpiScaleY, a.Top, Math.Max(a.Top, a.Bottom - Height));
        };
        timer.Start();
    }
    void EndEdgeDrag()
    {
        if (edgeDragTimer == null) return;
        edgeDragTimer.Stop(); edgeDragTimer = null;
        if (edgeDragSource?.IsMouseCaptured == true) edgeDragSource.ReleaseMouseCapture();
        edgeDragSource = null;
        if (edgeDragMoved) beforeEdge = new(Left, Top, beforeEdge.Width, beforeEdge.Height);
        else DockEdge();
    }
    DispatcherTimer? edgeDragTimer; UIElement? edgeDragSource; bool edgeDragMoved;
    int edgeDragStartX, edgeDragStartY; double edgeDragLeft, edgeDragTop;
    void MoveStep(int d)
    {
        if (Paragraph)
        {
            if (d > 0 && note.ProseIndex + 1 >= anchors.Count) NewParagraph();
            else JumpProse(note.ProseIndex + d);
            return;
        }
        var prev = note.Index;
        var (from, to) = Drill ? DrillChildRange() : (0, note.Rows.Count);
        if (from < 0) { from = Math.Clamp(prev, 0, note.Rows.Count); to = from; }
        for (int i = prev + d; i >= from && i < to; i += d) if (note.Rows[i].Step && (Drill || !note.Rows[i].ChildStep)) { NavigateTo(i); return; }
        if (d > 0)
        {
            var last = note.Rows.ElementAtOrDefault(to - 1);
            if (to > from && last is { Kind: "text", Text: "" } tail && note.Rows.Count > 1 && note.Rows[Math.Max(0, to - 2)].Kind == "image")
            {
                Snapshot(); tail.Kind = "step"; if (Drill) tail.Level = 1; note.Index = to - 1; Changed(tail);
            }
            else AppendStep();
        }
        else Status("已经是第一步");
    }
}
