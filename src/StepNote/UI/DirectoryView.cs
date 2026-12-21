namespace StepNote;
partial class PanelWindow
{
    bool memoTab;
    string query = "";
    void NewMemo() => Open(new Note { Type = "备忘录" });
    void DuplicateAs()
    {
        var copy = note.Copy(IsMemo ? "草稿" : "备忘录");
        if (IsMemo) copy.Rows = copy.Rows.SelectMany(p => p.Kind == "text" && p.Text.Trim() != "" ? Import.Auto(p.Text) : new List<Part> { p }).ToList();
        else foreach (var x in copy.Rows) { if (x.Step) x.Kind = "text"; x.Original = null; }
        Open(copy); Flush();
    }
    static UIElement Art(bool memo)
    {
        var canvas = new Canvas { Width = 92, Height = 72, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
        void Sheet(double x, double y, double angle, Brush fill, bool front)
        {
            var page = new Border { Width = 48, Height = 60, Background = fill, BorderBrush = Brush("#BCB4A6"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(angle) };
            Canvas.SetLeft(page, x); Canvas.SetTop(page, y); canvas.Children.Add(page);
            if (!front) return;
            var lines = new StackPanel { Margin = new Thickness(8, 9, 6, 3) }; page.Child = lines;
            lines.Children.Add(new Border { Background = Accent, Height = 3, Width = 14, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 7) });
            for (int j = 0; j < 3; j++)
            {
                var row = Line(); row.Margin = new Thickness(0, 0, 0, 5);
                if (!memo) row.Children.Add(new Border { Width = 6, Height = 6, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(1), BorderBrush = Muted, Margin = new Thickness(0, 0, 4, 0) });
                row.Children.Add(new Border { Height = 1.3, Width = (memo ? 28 : 19) - (j == 2 ? 7 : 0), Background = Brush("#969087"), Margin = Pad(0, 2.5) });
                lines.Children.Add(row);
            }
        }
        Sheet(13, 6, -14, Brush("#EDE7DD"), false); Sheet(28, 5, 8, Brush("#FFFDF9"), true);
        var pen = Glyph("\uE70F", 22, Accent); Canvas.SetLeft(pen, 64); Canvas.SetTop(pen, 43); canvas.Children.Add(pen);
        return canvas;
    }
    void LibraryPanel(DockPanel root)
    {
        var main = new DockPanel { Margin = new Thickness(18, 13, 18, 12) };
        root.Children.Add(main);
        var tabs = new DockPanel { Margin = new Thickness(0, 0, 0, 13) };
        Add(main, tabs, Dock.Top);
        var add = Btn("＋ 新建", () => { if (memoTab) NewMemo(); else NewNote(); }, true);
        add.Padding = Pad(11, 6); add.Margin = Pad(0, 4); Add(tabs, add, Dock.Right);
        void Tab(bool memo)
        {
            bool on = memo == memoTab;
            var btn = Btn(memo ? "备忘录" : "步骤", () => { memoTab = memo; query = ""; Build(); });
            btn.FontSize = 18; btn.FontWeight = on ? FontWeights.Bold : FontWeights.Normal; btn.Foreground = on ? Ink : Muted;
            btn.Margin = new Thickness(0); btn.Padding = Pad(1, 6);
            var border = new Border { Child = btn, BorderBrush = on ? Accent : Brushes.Transparent, BorderThickness = new Thickness(0, 0, 0, 2), Margin = new Thickness(0, 0, 18, 0) };
            Add(tabs, border, Dock.Left);
        }
        tabs.LastChildFill = false; Tab(false); Tab(true);
        var search = new DockPanel { Margin = Pad(11, 7) };
        var lens = Glyph("\uE721", 14, Muted); lens.Margin = new Thickness(0, 0, 8, 0); Add(search, lens, Dock.Left);
        var field = new TextBox { Text = query, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = new Thickness(0), Foreground = Ink, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
        var prompt = Txt(memoTab ? "搜索备忘录" : "搜索步骤和模板"); prompt.Foreground = Muted; prompt.IsHitTestVisible = false;
        var grid = new Grid(); grid.Children.Add(field); grid.Children.Add(prompt); search.Children.Add(grid);
        var bar = Rounded(search, Brush("#F0EEE9"), 9); bar.Margin = new Thickness(0, 0, 0, 8); Add(main, bar, Dock.Top);
        var marked = new HashSet<Note>();
        var clear = Btn("删除选中", () => Clear(marked)); clear.Foreground = Accent; Add(main, clear, Dock.Bottom);
        var list = new StackPanel(); var view = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        ThinScroll(view); var surface = new Grid(); surface.Children.Add(view); main.Children.Add(surface);
        var empty = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; surface.Children.Add(empty);
        void Selection()
        {
            clear.Visibility = marked.Count == 0 ? Visibility.Collapsed : Visibility.Visible; clear.Content = "删除所选草稿 (" + marked.Count + ")";
        }
        Action fit = () => { };
        surface.SizeChanged += (_, _) => fit();
        void Fill()
        {
            fit = () => { };
            query = field.Text; prompt.Visibility = query == "" ? Visibility.Visible : Visibility.Hidden;
            list.Children.Clear(); marked.Clear(); Selection(); view.ScrollToHome();
            var items = store.Notes.Where(n => !n.Blank && (n.Type == "备忘录") == memoTab && (n.Label.Contains(query, StringComparison.OrdinalIgnoreCase) || n.Rows.Any(p => p.Kind != "image" && p.Text.Contains(query, StringComparison.OrdinalIgnoreCase)))).OrderByDescending(n => n.Changed).ToList();
            empty.Children.Clear();
            if (items.Count == 0)
            {
                var art = Art(memoTab); empty.Children.Add(art);
                var title = Txt(query != "" ? "没有匹配的内容" : memoTab ? "还没有备忘录" : "还没有步骤", 16, true);
                title.HorizontalAlignment = HorizontalAlignment.Center; title.Margin = new Thickness(0, 14, 0, 5); empty.Children.Add(title);
                var sub = Txt(query != "" ? "试试其他关键词" : memoTab ? "随手记下文字、截图和待办" : "粘贴操作说明，保存常用流程", 12); sub.HorizontalAlignment = HorizontalAlignment.Center; sub.Foreground = Muted; empty.Children.Add(sub);
                var start = Btn(query != "" ? "清空搜索" : memoTab ? "写第一条备忘录  →" : "新建步骤  →", () => { if (query != "") field.Clear(); else if (memoTab) NewMemo(); else NewNote(); });
                start.Margin = new Thickness(0, 12, 0, 0); start.Foreground = Accent; start.HorizontalAlignment = HorizontalAlignment.Center; empty.Children.Add(start);
                void Fit() { art.Visibility = surface.ActualHeight < 192 ? Visibility.Collapsed : Visibility.Visible; sub.Visibility = surface.ActualHeight < 120 ? Visibility.Collapsed : Visibility.Visible; start.Visibility = surface.ActualHeight < 98 ? Visibility.Collapsed : Visibility.Visible; }
                fit = Fit; Fit(); return;
            }
            foreach (var cat in memoTab ? new[] { "置顶", "最近编辑" } : new[] { "进行中", "收藏模板", "历史草稿", "执行记录" })
            {
                var group = items.Where(x => (memoTab ? (x.Pinned ? "置顶" : "最近编辑") : x.Type == "模板" ? "收藏模板" : x.Type == "草稿" ? "历史草稿" : x.Complete ? "执行记录" : "进行中") == cat).ToList();
                if (group.Count == 0) continue;
                var heading = Txt(cat + "   " + group.Count, 12, true); heading.Margin = new Thickness(1, 12, 0, 3); heading.Foreground = Muted; list.Children.Add(heading);
                foreach (var x in group)
                {
                    var row = new DockPanel { Margin = new Thickness(0, 10, 0, 10) };
                    var outer = new Border { Child = row, BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = Rule, Background = Brushes.Transparent };
                    outer.MouseEnter += (_, _) => outer.Background = Pale; outer.MouseLeave += (_, _) => outer.Background = Brushes.Transparent;
                    list.Children.Add(outer);
                    if (x.Type == "草稿")
                    {
                        var check = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(1, 0, 10, 0), ToolTip = "选择草稿" }; CheckStyle(check);
                        check.Click += (_, _) => { if (check.IsChecked == true) marked.Add(x); else marked.Remove(x); Selection(); }; Add(row, check, Dock.Left);
                    }
                    var more = ToolIcon("\uE712", "更多操作", () =>
                    {
                        var menu = new ContextMenu { PlacementTarget = row };
                        Item(menu, "打开", () => Open(x));
                        if (memoTab) Item(menu, x.Pinned ? "取消置顶" : "置顶备忘录", () => { x.Pinned = !x.Pinned; store.Save(x); Fill(); });
                        Item(menu, memoTab ? "复制为步骤草稿" : "复制为备忘录", () => { Open(x); if (note == x) DuplicateAs(); });
                        menu.Items.Add(new Separator()); Item(menu, "删除", () => Clear(new[] { x })); menu.IsOpen = true;
                    });
                    more.Foreground = Muted; Add(row, more, Dock.Right);
                    if (x.Type == "模板") Add(row, Btn("开始", () => Start(x)), Dock.Right);
                    var thumb = Rounded(DrawIcon(memoTab ? "memo" : "step", x.Pinned ? Accent : Muted, 17), x.Pinned ? Brush("#F8EADC") : Soft, 8);
                    thumb.Height = thumb.Width = 31; thumb.Margin = new Thickness(0, 0, 10, 0); Add(row, thumb, Dock.Left);
                    var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Background = Brushes.Transparent };
                    var name = Txt(x.Label.Split('\n')[0].Trim(), 14, true); name.Margin = new Thickness(0, 0, 0, 4); label.Children.Add(name);
                    var preview = x.Rows.FirstOrDefault(r => r.Text.Trim() != "" && r.Kind != "image")?.Text.Replace("\r", "").Replace("\n", " ") ?? "图片";
                    var when = x.Changed.ToString(x.Changed.Date == DateTime.Today ? "HH:mm" : "MM/dd");
                    var sub = Txt(when + "   " + (memoTab ? preview : x.Type == "模板" ? x.Total + " 步" : x.Total == 0 ? "图文笔记" : $"{x.Count} / {x.Total} 步"), 12); sub.Foreground = Muted; label.Children.Add(sub);
                    label.MouseLeftButtonUp += (_, _) => Open(x); row.Children.Add(label);
                }
            }
        }
        field.TextChanged += (_, _) => Fill(); Fill();
    }
}


