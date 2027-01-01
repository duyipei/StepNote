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
    void LibraryPanel(DockPanel root)
    {
        var main = new DockPanel { Margin = new Thickness(14, 15, 14, 12) };
        root.Children.Add(main);
        var tabs = new DockPanel { Margin = new Thickness(4, 0, 4, 13), LastChildFill = false };
        Add(main, tabs, Dock.Top);
        var add = ActionButton("plus", "新建", memoTab ? "新建备忘录  Ctrl+M" : "新建步骤  Ctrl+N",
            () => { if (memoTab) NewMemo(); else NewNote(); }, primary: true);
        Add(tabs, add, Dock.Right);
        void SelectTab(bool memo)
        {
            if (memoTab == memo) return;
            memoTab = memo;
            query = "";
            Build();
        }
        var steps = Segment("step", "步骤", !memoTab, () => SelectTab(false), "步骤和模板");
        var memos = Segment("memo", "备忘录", memoTab, () => SelectTab(true), "备忘录");
        Add(tabs, Segments(steps, memos), Dock.Left);
        var search = new DockPanel { Margin = new Thickness(10, 2, 4, 2), MinHeight = 30 };
        Add(search, DrawIcon("search", Muted, 17), Dock.Left);
        var field = new TextBox
        {
            Text = query, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = Pad(6, 0),
            Foreground = Ink, CaretBrush = Accent, SelectionBrush = Accent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center
        };
        var reset = ActionButton("close", "", "清空搜索", () => { field.Clear(); field.Focus(); });
        Add(search, reset, Dock.Right);
        var prompt = Txt(memoTab ? "搜索备忘录" : "搜索步骤和模板", 13, false, Muted);
        prompt.Margin = Pad(8, 0);
        prompt.IsHitTestVisible = false;
        System.Windows.Automation.AutomationProperties.SetName(field, prompt.Text);
        var grid = new Grid();
        grid.Children.Add(field);
        grid.Children.Add(prompt);
        search.Children.Add(grid);
        var bar = Rounded(search, Chrome, 9);
        bar.BorderThickness = new Thickness(1);
        bar.BorderBrush = Rule;
        bar.Margin = new Thickness(4, 0, 4, 8);
        field.IsKeyboardFocusedChanged += (_, _) =>
        {
            bar.BorderBrush = field.IsKeyboardFocused ? Accent : Rule;
            bar.Background = field.IsKeyboardFocused ? Paper : Chrome;
        };
        Add(main, bar, Dock.Top);
        Note? firstResult = null;
        field.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || firstResult == null) return;
            e.Handled = true;
            Open(firstResult);
        };
        main.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control) return;
            field.Focus();
            field.SelectAll();
            e.Handled = true;
        };
        var marked = new HashSet<Note>();
        var clear = Btn("删除选中", () => Clear(marked)); clear.Foreground = Tone("Danger"); Add(main, clear, Dock.Bottom);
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
            reset.Visibility = field.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            query = field.Text; prompt.Visibility = query == "" ? Visibility.Visible : Visibility.Hidden;
            firstResult = null;
            list.Children.Clear(); marked.Clear(); Selection(); view.ScrollToHome();
            var items = store.Notes.Where(n => !n.Blank && (n.Type == "备忘录") == memoTab && (n.Label.Contains(query, StringComparison.OrdinalIgnoreCase) || n.Rows.Any(p => p.Kind != "image" && p.Text.Contains(query, StringComparison.OrdinalIgnoreCase)))).OrderByDescending(n => n.Changed).ToList();
            // Open notes with a deadline float above the recency groups so the next thing to do comes first.
            if (!memoTab) items = items.OrderBy(n => n.Due.HasValue && n.Type != "模板" && !n.Complete ? 0 : 1).ThenBy(n => n.Due).ThenByDescending(n => n.Changed).ToList();
            empty.Children.Clear();
            if (items.Count == 0)
            {
                var art = Art(memoTab); empty.Children.Add(art);
                var title = Txt(query != "" ? "没有匹配的内容" : memoTab ? "还没有备忘录" : "还没有步骤", 16, true);
                title.HorizontalAlignment = HorizontalAlignment.Center; title.Margin = new Thickness(0, 14, 0, 5); empty.Children.Add(title);
                var sub = Txt(query != "" ? "试试其他关键词" : memoTab ? "随手记下文字、截图和待办" : "粘贴操作说明，保存常用流程", 12); sub.HorizontalAlignment = HorizontalAlignment.Center; sub.Foreground = Muted; empty.Children.Add(sub);
                var start = Btn(query != "" ? "清空搜索" : memoTab ? "写第一条备忘录  →" : "新建步骤  →", () => { if (query != "") field.Clear(); else if (memoTab) NewMemo(); else NewNote(); });
                start.Margin = new Thickness(0, 12, 0, 0); start.Foreground = Accent; start.HorizontalAlignment = HorizontalAlignment.Center; empty.Children.Add(start);
                void Fit() { art.Visibility = surface.ActualHeight < 211 ? Visibility.Collapsed : Visibility.Visible; sub.Visibility = surface.ActualHeight < 120 ? Visibility.Collapsed : Visibility.Visible; start.Visibility = surface.ActualHeight < 98 ? Visibility.Collapsed : Visibility.Visible; }
                fit = Fit; Fit(); return;
            }
            foreach (var cat in memoTab ? new[] { "接下来", "置顶", "最近编辑" } : new[] { "接下来", "进行中", "收藏模板", "历史草稿", "执行记录" })
            {
                var group = items.Where(x => (memoTab ? (x.Pinned ? "置顶" : "最近编辑") : x.Type == "模板" ? "收藏模板" : x.Type == "草稿" ? "历史草稿" : x.Complete ? "执行记录" : "进行中") == cat).ToList();
                // "接下来" leads with the nearest deadline; the recency groups keep every open note.
                if (cat == "接下来") group = group.Where(x => x.Due.HasValue).OrderBy(x => x.Due).ToList();
                if (group.Count == 0) continue;
                var heading = Line(Txt(cat, 12, true, Muted));
                var total = Txt(group.Count.ToString(), 11, true, Muted);
                total.Margin = Pad(6, 1);
                var count = Rounded(total, Soft, 6);
                count.Margin = new Thickness(6, 0, 0, 0);
                heading.Children.Add(count);
                heading.Margin = new Thickness(6, 11, 0, 4);
                list.Children.Add(heading);
                foreach (var x in group)
                {
                    firstResult ??= x;
                    var row = new DockPanel { Margin = new Thickness(7, 9, 4, 9) };
                    var outer = Rounded(row, Brushes.Transparent, 9);
                    outer.MouseEnter += (_, _) => outer.Background = Chrome;
                    outer.MouseLeave += (_, _) => outer.Background = Brushes.Transparent;
                    list.Children.Add(outer);
                    if (x.Type == "草稿")
                    {
                        var check = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(1, 0, 10, 0), ToolTip = "选择草稿" }; CheckStyle(check);
                        check.Click += (_, _) => { if (check.IsChecked == true) marked.Add(x); else marked.Remove(x); Selection(); }; Add(row, check, Dock.Left);
                    }
                    var more = ActionButton("more", "", "更多操作", () =>
                    {
                        var menu = Popup(row);
                        Item(menu, "打开", () => Open(x));
                        if (memoTab) Item(menu, x.Pinned ? "取消置顶" : "置顶备忘录", () => { x.Pinned = !x.Pinned; store.Save(x); Fill(); });
                        else Item(menu, x.Due.HasValue ? "修改截止日期…" : "设置截止日期…", () => DueDialogFor(x));
                        if (!memoTab && x.Due.HasValue) Item(menu, "清除截止日期", () => SetDue(x, null));
                        Item(menu, memoTab ? "复制为步骤草稿" : "复制为备忘录", () => { Open(x); if (note == x) DuplicateAs(); });
                        menu.Items.Add(new Separator()); Item(menu, "删除", () => Clear(new[] { x })); menu.IsOpen = true;
                    });
                    Add(row, more, Dock.Right);
                    if (x.Type == "模板")
                    {
                        var start = Btn("开始", () => Start(x));
                        start.Foreground = Strong;
                        start.Background = Tint;
                        start.FontSize = 12;
                        Add(row, start, Dock.Right);
                    }
                    if (x.Type != "草稿")
                    {
                        var thumb = NoteIcon(x);
                        thumb.Margin = new Thickness(0, 0, 11, 0);
                        thumb.Cursor = Cursors.Hand;
                        thumb.MouseLeftButtonUp += (_, _) => Open(x);
                        Add(row, thumb, Dock.Left);
                    }
                    var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    var name = SearchText(x.Label.Split('\n')[0].Trim(), query, true);
                    name.Margin = new Thickness(0, 0, 0, 3);
                    label.Children.Add(name);
                    var when = x.Changed.ToString(x.Changed.Date == DateTime.Today ? "HH:mm" : "MM/dd");
                    var excerpt = x.Rows.FirstOrDefault(r => r.Kind != "image" && r.Text.Trim() != "" &&
                        r.Text.Contains(query, StringComparison.OrdinalIgnoreCase));
                    string detail = x.Type == "模板" ? x.Total + " 步" : x.Total == 0 ? "图文笔记" : $"{x.Count} / {x.Total} 步";
                    if (memoTab || query.Length > 0 && excerpt != null)
                    {
                        detail = (excerpt ?? x.Rows.FirstOrDefault(r => r.Kind != "image" && r.Text.Trim() != ""))?.Text ?? "图片";
                        int offset = detail.IndexOf(query, StringComparison.OrdinalIgnoreCase);
                        if (offset > 6) detail = "…" + detail[(offset - 5)..];
                        detail = detail.Replace("\r", "").Replace('\n', ' ');
                    }
                    var meta = new DockPanel();
                    var time = Txt(when, 12, false, Muted);
                    time.Margin = new Thickness(0, 0, 10, 0);
                    Add(meta, time, Dock.Left);
                    if (!memoTab && x.Due is { } deadline)
                    {
                        bool late = x.Overdue;
                        var dueLabel = Txt((late ? "逾期 " : "") + Deadlines.When(deadline, DateTime.Today) + " " + deadline.ToString("HH:mm"), 11.5, true, late ? Tone("Danger") : Strong);
                        var chip = Rounded(Line(DrawIcon("calendar", late ? Tone("Danger") : Body, 11), Spaced(dueLabel, 3)), late ? Tint : Soft, 6);
                        chip.Padding = new Thickness(6, 0, 6, 0);
                        chip.Margin = new Thickness(0, 0, 10, 0);
                        chip.VerticalAlignment = VerticalAlignment.Center;
                        chip.Cursor = Cursors.Hand;
                        chip.ToolTip = Deadlines.Describe(deadline, DateTime.Now) + "\n点击修改截止日期";
                        System.Windows.Automation.AutomationProperties.SetName(chip, "截止 " + dueLabel.Text);
                        chip.MouseLeftButtonUp += (_, e) => { e.Handled = true; DueDialogFor(x); };
                        Add(meta, chip, Dock.Left);
                    }
                    meta.Children.Add(SearchText(detail, query, false));
                    label.Children.Add(meta);
                    var open = Btn("", () => Open(x));
                    open.Content = label;
                    open.Template = (ControlTemplate)Application.Current.FindResource("ListEntry");
                    System.Windows.Automation.AutomationProperties.SetName(open, x.Label);
                    row.Children.Add(open);
                }
            }
        }
        field.TextChanged += (_, _) => Fill(); Fill();
    }

    static TextBlock SearchText(string text, string term, bool title)
    {
        var label = Txt(text, title ? 14 : 12, title, title ? Ink : Muted);
        label.SetResourceReference(FontFamilyProperty, "ReadingFont");
        int match = term.Length == 0 ? -1 : text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        if (match < 0) return label;
        label.Inlines.Clear();
        label.Inlines.Add(text[..match]);
        label.Inlines.Add(new System.Windows.Documents.Run(text.Substring(match, term.Length))
        {
            Background = Tint, Foreground = Strong, FontWeight = FontWeights.Medium
        });
        label.Inlines.Add(text[(match + term.Length)..]);
        return label;
    }

    static Border NoteIcon(Note item)
    {
        var (key, color, fill) = item.Type switch
        {
            "模板" => ("star", Accent, Tint),
            "备忘录" when item.Pinned => ("pin", Accent, Tint),
            "备忘录" => ("memo", Body, Soft),
            _ when item.Complete => ("saved", Success, Tint),
            _ => ("step", Accent, Tint)
        };
        var frame = Rounded(DrawIcon(key, color, 19), fill, 10);
        frame.Width = frame.Height = 34;
        return frame;
    }
}
