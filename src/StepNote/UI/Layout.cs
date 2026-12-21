using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StepNote;
partial class PanelWindow
{
    Note note;
    bool IsMemo => note.Type == "备忘录";
    static readonly Brush Paper = Brush("#FFFEFC"), Rule = Brush("#E9E6DF"), Accent = Brush("#AD5324");
    static TextBlock Glyph(string code, double size, Brush color)
    {
        var icon = Txt(code, size); icon.Foreground = color; icon.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); return icon;
    }
    bool changing, library;
    Border shell = new(), paper = new();
    TextBlock passInfo = new(), status = new(), counter = new();
    DockPanel countLine = new();
    ProgressBar progress = new();
    ScrollViewer scroll = new();
    FrameworkElement? welcome;
    StackPanel rows = new();
    TextBox title = new();
    static SolidColorBrush Brush(string hex) { var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!; b.Freeze(); return b; }
    static readonly Brush Ink = Brush("#292722"), Charcoal = Brush("#302F2C"), Muted = Brush("#746F67"), Pale = Brush("#EFECE6");
    static Thickness Pad(double x, double y) => new(x, y, x, y);
    static TextBlock Txt(string text, double size = 13, bool bold = false) => new() { Text = text, FontSize = size, Foreground = Ink, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    static Button Btn(string text, Action fn, bool active = false, string hint = "")
    {
        var b = new Button { Content = text, Foreground = active ? Brushes.White : Ink, Background = active ? Charcoal : Brush("#00FFFFFF"), BorderThickness = new Thickness(0), Padding = Pad(8, 5), Margin = new Thickness(2), MinHeight = 28, Cursor = Cursors.Hand, FontSize = 13 };
        if (hint != "") b.ToolTip = hint;
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8)); border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var cp = new FrameworkElementFactory(typeof(ContentPresenter)); cp.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); border.AppendChild(cp);
        b.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        b.MouseEnter += (_, _) => b.Background = active ? Brush("#484640") : Pale; b.MouseLeave += (_, _) => b.Background = active ? Charcoal : Brush("#00FFFFFF");
        b.Click += (_, _) => fn(); return b;
    }
    static Button ToolIcon(string glyph, string name, Action fn, bool active = false)
    {
        var b = Btn(glyph, fn, active, name); b.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); b.FontSize = 15; b.Padding = new Thickness(6); System.Windows.Automation.AutomationProperties.SetName(b, name); return b;
    }
    static StackPanel Line(params UIElement[] controls) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var c in controls) s.Children.Add(c); return s; }
    static void Add(DockPanel p, UIElement item, Dock side) { DockPanel.SetDock(item, side); p.Children.Add(item); }
    static Border Rounded(UIElement c, Brush color, double r = 10) => new() { Child = c, Background = color, CornerRadius = new CornerRadius(r) };
    void Build()
    {
        if (!Paragraph && !IsMemo && note.Blank && note.Rows.Count == 1) note.Rows[0].Kind = "step";
        changing = true;
        MinWidth = edge ? 0 : mini ? 254 : 288; MinHeight = edge ? 0 : mini ? 175 : 276;
        shell = new() { BorderThickness = new Thickness(1), Margin = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(0) };
        Content = shell;
        if (edge)
        {
            shell.Padding = new Thickness(0); shell.CornerRadius = new CornerRadius(10);
            shell.Child = Btn(note.Total == 0 ? "展开" : "✓\n" + note.Count + "\n/\n" + note.Total, DockEdge, true, "展开 StepNote"); changing = false; Visuals(); return;
        }
        var root = new DockPanel(); shell.Child = root;
        Header(root);
        passInfo = Txt("鼠标穿透中     Alt + " + prefs.PassKey + "  恢复操作", 13, true);
        passInfo.TextAlignment = TextAlignment.Center; passInfo.Background = Pale; passInfo.Padding = Pad(2, 5);
        Add(root, passInfo, Dock.Top);
        if (library) { LibraryPanel(root); ResizeFrame(); changing = false; Visuals(); return; }
        var body = new Grid(); root.Children.Add(body);
        root = new DockPanel(); body.Children.Add(root);
        var foot = new DockPanel { Margin = new Thickness(10, 7, 15, 7) };
        var footer = Surface(foot, false); Add(root, footer, Dock.Bottom);
        if (mini)
        {
            Add(foot, miniBack = Btn("‹  上一步", () => MoveStep(-1)), Dock.Left);
            Add(foot, miniNext = Btn("下一步  ›", () => MoveStep(1)), Dock.Right);
        }
        else
        {
            Add(foot, ActionButton("plus", "", IsMemo ? "新建备忘录  Ctrl+M" : "新建草稿  Ctrl+N", () => { if (IsMemo) NewMemo(); else NewNote(); }), Dock.Left);
            Add(foot, ActionButton(Paragraph ? "memo" : "step", Paragraph ? "分段" : "加步骤", Paragraph ? "末尾新增一段" : "添加可勾选的步骤", () => { if (Paragraph) NewParagraph(); else AppendStep(); }), Dock.Left);
            var compact = Btn("极简", Mini, true, "切换精简窗口");
            compact.Padding = Pad(11, 5); compact.FontSize = 12; Add(foot, compact, Dock.Right);
            if (!IsMemo) Add(foot, ActionButton("star", "", note.Type == "模板" ? "从模板新建任务" : "收藏为模板", Collect, Muted), Dock.Right);
            Add(foot, Divider(), Dock.Right);
            Add(foot, ActionButton("pass", "", "鼠标穿透  Alt+" + prefs.PassKey, Pass), Dock.Right);
        }
        status = Txt(mini ? "" : note.Type + " · 本地保存", 11); status.Foreground = Muted; status.TextAlignment = TextAlignment.Center; foot.Children.Add(status);
        if (!mini && clean) footer.Visibility = Visibility.Collapsed;
        foot.SizeChanged += (_, _) => { if (!mini) status.Visibility = ActualWidth < 370 ? Visibility.Collapsed : Visibility.Visible; };
        var inside = new DockPanel { Margin = mini ? new Thickness(15, 0, 10, 2) : new Thickness(17, 12, 15, 8) }; paper = Rounded(inside, Brushes.White, 12); root.Children.Add(paper);
        if (!mini)
        {
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 3) }; Add(inside, top, Dock.Top); Add(top, navigator = new StackPanel { VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            if (IsMemo) Add(top, ToolIcon("\uE8AB", "备忘录目录", Library), Dock.Right);

            title = new() { Text = note.Title, FontWeight = FontWeights.SemiBold, FontSize = 20, VerticalContentAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(0), Foreground = Ink, Background = Brushes.Transparent, Padding = Pad(2, 3), MaxLength = 120, ToolTip = "输入标题，留空自动取首行" };
            var titleGrid = new Grid(); titleGrid.Children.Add(title);
            var placeholder = Txt(IsMemo ? "备忘录标题" : Paragraph ? "段落标题" : note.Blank ? "步骤标题" : note.Label, 20, true); placeholder.Margin = Pad(3, 0); placeholder.IsHitTestVisible = false; placeholder.Foreground = note.Blank || IsMemo || Paragraph ? Brush("#99948C") : Ink;
            void Hint() => placeholder.Visibility = title.Text.Length == 0 && !title.IsFocused ? Visibility.Visible : Visibility.Hidden;
            title.TextChanged += (_, _) => { note.Title = title.Text; Dirty(); Hint(); }; title.GotFocus += (_, _) => Hint(); title.LostFocus += (_, _) => Hint();
            titleGrid.Children.Add(placeholder); Hint(); top.Children.Add(titleGrid);
        }
        var line = countLine = new DockPanel { Margin = new Thickness(3, 5, 4, 8) }; Add(inside, line, Dock.Top);
        counter = Txt("", 11); counter.Foreground = Muted; Add(line, counter, Dock.Right);
        progress = new() { Minimum = 0, Height = 3, BorderThickness = new Thickness(0), Background = Pale, Foreground = Accent, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        line.Children.Add(progress);
        AddNavigation(inside);
        scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false };
        ThinScroll(scroll); rows = new(); scroll.Content = rows;
        var canvas = new Grid(); inside.Children.Add(canvas); canvas.Children.Add(scroll);
        welcome = null;
        if (note.Blank && !mini && !library && !IsMemo && !Paragraph)
        {
            var intro = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 24, 0, 0) };
            var art = Art(false); intro.Children.Add(art);
            var h = Txt("按 Ctrl + V 粘贴文字或截图", 15, true); h.HorizontalAlignment = HorizontalAlignment.Center; h.Margin = new Thickness(0, 16, 0, 6); intro.Children.Add(h);
            var detail = Txt("也可以直接在正文输入", 12); detail.Foreground = Muted; detail.HorizontalAlignment = HorizontalAlignment.Center; intro.Children.Add(detail);
            intro.MouseLeftButtonDown += (_, e) => { if (!e.Handled) editors.Values.FirstOrDefault()?.Focus(); };
            var memo = Btn("写备忘录", NewMemo, false, "Ctrl + M"); memo.Foreground = Accent; memo.HorizontalAlignment = HorizontalAlignment.Center;
            memo.Margin = Pad(0, 7); intro.Children.Add(memo); canvas.Children.Add(intro); welcome = intro;
            canvas.SizeChanged += (_, _) => intro.Visibility = note.Blank && note.Rows.Count == 1 && canvas.ActualHeight > 270 ? Visibility.Visible : Visibility.Collapsed;
        }
        canvas.MouseLeftButtonDown += (_, e) => { if (e.OriginalSource == canvas || e.OriginalSource is ScrollViewer || e.OriginalSource is ScrollContentPresenter) editors.Values.LastOrDefault()?.Focus(); };
        scroll.ScrollChanged += (_, e) => { if (!mini && !changing && e.VerticalChange != 0) { note.Offset = scroll.VerticalOffset; Dirty(false); } };
        ResizeFrame();
        changing = false; Visuals();
        Render();
    }
    void UpdateCount()
    {
        if (welcome != null && (!note.Blank || note.Rows.Count != 1)) welcome.Visibility = Visibility.Collapsed;
        countLine.Visibility = Paragraph || mini || note.Total == 0 ? Visibility.Collapsed : Visibility.Visible;
        progress.Maximum = Math.Max(1, note.Total); progress.Value = note.Count;
        counter.Text = note.Total == 0 ? "自由笔记" : $"已完成 {note.Count}/{note.Total}";
        RefreshNavigation();
    }
    void Status(string s) { status.Text = s; status.ToolTip = s; }
    void Shape(double w, double h, double x, double y)
    {
        changing = true; MinWidth = MinHeight = 0; Width = w; Height = h; Left = x; Top = y; changing = false; Build();
    }
    void Mini()
    {
        if (library) library = false;
        mini = !mini; var a = SystemParameters.WorkArea;
        if (mini)
        {
            if (!Paragraph && note.Rows.ElementAtOrDefault(note.Index)?.Step != true) note.Index = Math.Max(0, note.Rows.FindIndex(x => x.Step && !x.Done));
            Shape(Math.Min(a.Width, prefs.MiniWidth), Math.Min(a.Height, prefs.MiniHeight), Left, Top);
        }
        else { Shape(normal.Width, normal.Height, normal.X, normal.Y); if (!Paragraph && note.Total > 0) { var target = scroll; Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (target == scroll && !edge && !mini && !library && note.Index < rows.Children.Count) NavigateTo(note.Index); })); } }
    }
    Rect beforeEdge;
    void DockEdge()
    {
        if (!edge)
        {
            beforeEdge = new(Left, Top, Width, Height); edge = true; var a = SystemParameters.WorkArea;
            Shape(53, 125, a.Right - 53, Math.Clamp(Top, a.Top, a.Bottom - 125));
        }
        else { edge = false; Shape(beforeEdge.Width, beforeEdge.Height, beforeEdge.X, beforeEdge.Y); }
    }
    void MoveStep(int d)
    {
        if (Paragraph)
        {
            if (d > 0 && note.ProseIndex + 1 >= anchors.Count) NewParagraph();
            else JumpProse(note.ProseIndex + d);
            return;
        }
        var prev = note.Index;
        for (int i = prev + d; i >= 0 && i < note.Rows.Count; i += d) if (note.Rows[i].Step) { NavigateTo(i); return; }
        if (d > 0)
        {
            if (note.Rows.Last() is { Kind: "text", Text: "" } tail && note.Rows.Count > 1 && note.Rows[^2].Kind == "image")
            {
                Snapshot(); tail.Kind = "step"; note.Index = note.Rows.Count - 1; Changed(tail);
            }
            else AppendStep();
        }
        else Status("已经是第一步");
    }
}






