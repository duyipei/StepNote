using System.Windows.Threading;
namespace StepNote;
partial class PanelWindow
{
    readonly Dictionary<Part, TextBox> editors = new();
    readonly Dictionary<Part, TextBlock> childBadges = new();
    readonly Dictionary<TextBox, Action<IDataObject>> pasteHandlers = new();
    readonly Stack<List<Part>> undo = new();
    bool undoImage;
    void HandlePaste(TextBox? target, Func<IDataObject?> read)
    {
        if (edge || passing || library && target == null) return;
        try
        {
            var data = read(); if (data == null) return;
            if (AutoAnalyze(target, data)) return;
            string? source = Ai.Enabled && CanAnalyze && note.Blank && target != title && (target == null || pasteHandlers.ContainsKey(target))
                ? data.GetData(DataFormats.UnicodeText) as string : null;
            PasteLocally(target, data);
            if (!string.IsNullOrWhiteSpace(source) && !note.Blank && note.Rows.All(x => x.Kind != "image"))
                lastPaste = (note, revision, source);
        }
        catch (Exception ex) { if (testing) throw; Status("粘贴失败：" + ex.Message); }
    }
    void PasteLocally(TextBox? target, IDataObject data)
    {
        if (!library && !mini && target == title)
        {
            var text = data.GetData(DataFormats.UnicodeText) as string;
            if (string.IsNullOrEmpty(text) || text.Contains('\n') || text.Contains('\r') || text.Length > title.MaxLength || Import.Parse(text).Any(x => x.Step))
            {
                target = note.Rows.Count == 1 && note.Rows[0].Text == "" ? editors.GetValueOrDefault(note.Rows[0]) : null;
                target?.Focus();
            }
        }
        if (target != null)
        {
            if (pasteHandlers.TryGetValue(target, out var paste)) { paste(data); return; }
            if (data.GetData(DataFormats.UnicodeText) is string str && !target.IsReadOnly)
            {
                if (!target.AcceptsReturn) str = str.Replace("\r", "").Replace('\n', ' ');
                if (target.MaxLength > 0) str = str[..Math.Min(str.Length, Math.Max(0, target.MaxLength - target.Text.Length + target.SelectionLength))];
                int pos = target.SelectionStart; target.SelectedText = str; target.Select(Math.Min(pos + str.Length, target.Text.Length), 0);
            }
            return;
        }
        if (mini) Mini();
        if (note.Rows.Last().Text != "" || note.Rows.Last().Kind == "image") { note.Rows.Add(new()); Render(); }
        var dest = editors[note.Rows.Last()]; dest.Focus(); pasteHandlers[dest](data);
    }
    void Snapshot()
    {
        if (undo.Count >= 50) undo.Clear();
        undo.Push(note.Rows.Select(p => p.Clone(true)).ToList());
    }
    void Undo()
    {
        undoImage = false;
        if (undo.Count == 0) { Status("暂无结构修改"); return; }
        note.Rows = undo.Pop(); note.Index = 0;
        if (drillParent != null && !note.Rows.Contains(drillParent)) drillParent = null;
        Changed();
    }
    void Changed(Part? focus = null)
    {
        if (note.Rows.Count == 0) note.Rows.Add(new());
        note.Index = Math.Clamp(note.Index, 0, note.Rows.Count - 1);
        Dirty(); Render(focus);
    }
    void Render(Part? focus = null)
    {
        if (edge || library) return;
        if (!Paragraph && !IsMemo) Import.GroupCommands(note.Rows, note);
        ScanParagraphs();
        var offset = note.Offset;
        rows.Children.Clear(); editors.Clear(); pasteHandlers.Clear(); childBadges.Clear();
        stepDueText.Clear(); stepDueChips.Clear();
        if (note.Rows.Count == 0) note.Rows.Add(new());
        int start = 0, end = note.Rows.Count;
        if (Drill)
        {
            int parent = note.Rows.IndexOf(drillParent!);
            if (parent < 0) { LeaveDrill(); return; }
            var (a, b) = ChildRange(parent);
            start = a >= 0 ? a : parent;
            end = a >= 0 ? b : parent + 1;
        }
        else if (mini && !Paragraph && note.Total > 0)
        {
            start = Math.Clamp(note.Index, 0, note.Rows.Count - 1);
            if (!note.Rows[start].Step) { start = note.Rows.FindIndex(x => x.Step); note.Index = start; }
        }
        bool underStep = false;
        for (int j = start; j < end; j++)
        {
            Part p = note.Rows[j];
            if (!Paragraph && j + 1 < note.Rows.Count && Import.CodePair(p, note.Rows[j + 1]) && !p.Step)
            {
                rows.Children.Add(new Border { Visibility = Visibility.Collapsed }); continue;
            }
            string language = p.Kind == "code" ? CodeLanguage(p) : "";
            if (j > start && !Paragraph && !p.Step && !note.Rows[j - 1].Step && Import.CodePair(note.Rows[j - 1], p)) language = Import.Lang(note.Rows[j - 1].Text);
            if (mini && j > start && p.Step) break;
            bool nested = !mini && !Drill && p.ChildStep;
            double indent = mini ? 5 : 9;
            if (nested || !p.Step && underStep && p.Kind != "code") indent += 27;
            var row = new DockPanel { Tag = p, AllowDrop = true, Background = Brushes.Transparent };
            double gap = mini ? 0 : p.Step ? nested ? 7 : j == start ? 8 : 15 : 0;
            row.Margin = new Thickness(indent, gap, 5, j == end - 1 ? 8 : 0);
            if (p.Step) underStep = true;
            rows.Children.Add(row);
            row.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(typeof(Part)) ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
            row.Drop += (_, e) => { if (e.Data.GetData(typeof(Part)) is Part from && from != p) { Reorder(from, p); e.Handled = true; } };
            var menu = ActionButton("grip", "", "行操作 · 按住拖动排序", () => { }, Muted);
            menu.Width = 20;
            menu.Padding = new Thickness(1);
            menu.Opacity = 0;
            void ShowHandle() => menu.Opacity = row.IsMouseOver || menu.IsKeyboardFocused ? 1 : 0;
            row.MouseEnter += (_, _) => ShowHandle();
            row.MouseLeave += (_, _) => ShowHandle();
            menu.IsKeyboardFocusedChanged += (_, _) => ShowHandle();
            menu.Cursor = Cursors.SizeAll;
            Point down = new(); bool drag = false;
            menu.PreviewMouseLeftButtonDown += (_, e) => { down = e.GetPosition(menu); drag = false; };
            menu.PreviewMouseMove += (_, e) =>
            {
                if (!drag && menu.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed && (e.GetPosition(menu) - down).Length > 6)
                {
                    drag = true; menu.ReleaseMouseCapture(); DragDrop.DoDragDrop(menu, new DataObject(typeof(Part), p), DragDropEffects.Move);
                }
            };
            menu.Click += (_, _) => { if (!drag) PartMenu(menu, p); };
            menu.VerticalAlignment = VerticalAlignment.Top; Add(row, menu, Dock.Right);
            if (p.Step)
            {
                var cb = new CheckBox
                {
                    IsChecked = p.Done, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 3, 3, 0), ToolTip = p.Done ? "标记未完成" : "标记完成"
                };
                System.Windows.Automation.AutomationProperties.SetName(cb, p.Text.Length == 0 ? "完成步骤" : p.Text);
                CheckStyle(cb);
                Add(row, cb, Dock.Left);
                void SyncCheck()
                {
                    p.Done = cb.IsChecked == true;
                    // Checking a step off retires its deadline; unchecking brings it back.
                    p.DueDone = p.Done;
                    cb.ToolTip = p.Done ? "标记未完成" : "标记完成";
                    note.Finished = false;
                    note.Index = note.Rows.IndexOf(p);
                    Dirty();
                    UpdateCount();
                    if (editors.TryGetValue(p, out var editor))
                    {
                        StyleText(editor, p);
                        if (editor.Tag is Action show) show();
                    }
                    if (p.ChildStep)
                    {
                        var parent = DirectParent(p);
                        if (childBadges.TryGetValue(parent, out var badge))
                            badge.Text = $"{DoneChildCount(parent)}/{ChildCount(parent)}";
                    }
                }
                cb.Checked += (_, _) => SyncCheck();
                cb.Unchecked += (_, _) => SyncCheck();
                if (p.TopStep && !mini && !Drill && !Paragraph && !IsMemo)
                {
                    if (Ready && CanAnalyze)
                    {
                        var refine = ActionButton("spark", "", "AI 细化这一步", () => OpenAnalysis(p), Strong);
                        refine.VerticalAlignment = VerticalAlignment.Top;
                        refine.Padding = new Thickness(2);
                        refine.Opacity = 0;
                        void ShowAi() => refine.Opacity = row.IsMouseOver || refine.IsKeyboardFocused ? 1 : 0;
                        row.MouseEnter += (_, _) => ShowAi();
                        row.MouseLeave += (_, _) => ShowAi();
                        refine.IsKeyboardFocusedChanged += (_, _) => ShowAi();
                        Add(row, refine, Dock.Right);
                    }
                    int count = ChildCount(p);
                    if (count > 0)
                    {
                        var enter = Btn("", () => EnterDrill(p), false, "查看子步骤");
                        enter.Padding = Pad(5, 2);
                        enter.MinHeight = 22;
                        enter.Margin = new Thickness(3, 4, 1, 0);
                        enter.VerticalAlignment = VerticalAlignment.Top;
                        enter.Background = Tint;
                        var badge = Txt($"{DoneChildCount(p)}/{count}", 11.5, true, Strong);
                        childBadges[p] = badge;
                        enter.Content = Line(badge, DrawIcon("right", Strong, 12));
                        Add(row, enter, Dock.Right);
                    }
                    row.PreviewMouseLeftButtonDown += (_, e) =>
                    {
                        if (e.ClickCount != 2) return;
                        if (e.OriginalSource is DependencyObject src)
                        {
                            for (var d = src; d != null; d = System.Windows.Media.VisualTreeHelper.GetParent(d))
                                if (d is TextBox or System.Windows.Controls.Primitives.ButtonBase or CheckBox) return;
                        }
                        e.Handled = true; EnterDrill(p);
                    };
                }
            }
            if (p.Kind == "image")
            {
                var image = new Image { Source = store.Image(p.Text), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Margin = Pad(3, 4), Cursor = Cursors.Arrow, ToolTip = "右键打开图片菜单" };
                var imageMenu = Popup();
                Item(imageMenu, "查看大图", () =>
                {
                    var large = new Window { Title = "StepNote · 图片", Owner = this, Width = Math.Min(950, SystemParameters.WorkArea.Width * .85), Height = SystemParameters.WorkArea.Height * .78, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new Image { Source = image.Source, Stretch = Stretch.Uniform }, Background = Chrome };
                    large.KeyDown += (_, e) => { if (e.Key == Key.Escape) large.Close(); }; large.ShowDialog();
                });
                Item(imageMenu, "删除此图片", () => Delete(p));
                image.ContextMenu = imageMenu;
                var overlay = new Grid { MinHeight = 38, Background = Brushes.Transparent };
                var frame = new Border { Child = image, BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent, CornerRadius = new CornerRadius(5), Focusable = true, FocusVisualStyle = null };
                System.Windows.Automation.AutomationProperties.SetName(frame, "图片，选中后按 Delete 删除");
                image.ToolTip = "单击选中 · Delete 删除 · 右键查看大图";
                overlay.Children.Add(frame);
                var remove = Btn("删除", () => Delete(p), true, "删除此图片");
                remove.Background = Brush("#A73530");
                remove.Foreground = Brushes.White;
                remove.HorizontalAlignment = HorizontalAlignment.Right; remove.VerticalAlignment = VerticalAlignment.Top;
                remove.Margin = new Thickness(0, 5, 6, 0); remove.FontSize = 12; remove.Padding = Pad(10, 4);
                overlay.Children.Add(remove);
                void Selection()
                {
                    frame.BorderBrush = frame.IsKeyboardFocused ? Accent : Brushes.Transparent;
                    remove.Visibility = overlay.IsMouseOver || overlay.IsKeyboardFocusWithin ? Visibility.Visible : Visibility.Collapsed;
                }
                overlay.MouseEnter += (_, _) => Selection(); overlay.MouseLeave += (_, _) => Selection();
                overlay.IsKeyboardFocusWithinChanged += (_, _) => Selection();
                frame.IsKeyboardFocusedChanged += (_, _) => Selection();
                frame.MouseLeftButtonDown += (_, e) => { frame.Focus(); e.Handled = true; };
                frame.PreviewKeyDown += (_, e) =>
                {
                    if (e.Key != Key.Delete && e.Key != Key.Back) return;
                    e.Handled = true; if (!e.IsRepeat) Delete(p);
                };
                Selection(); row.Children.Add(overlay); continue;
            }
            var box = new TextBox { Text = p.Text, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, BorderThickness = new Thickness(0), Padding = Pad(2, 2), MinHeight = p.Step ? 30 : 25, SelectionBrush = Accent, CaretBrush = Accent, Background = Brushes.Transparent, AllowDrop = false, VerticalContentAlignment = VerticalAlignment.Center };
            if (language == "")
            {
                box.SetResourceReference(FontFamilyProperty, "ReadingFont");
                box.SetResourceReference(TextBox.PaddingProperty, "EditorPadding");
            }
            editors[p] = box; StyleText(box, p);
            if (Paragraph)
            {
                box.GotKeyboardFocus += (_, _) => ProsePosition(p, box.CaretIndex);
                box.SelectionChanged += (_, _) => { if (box.IsKeyboardFocused) ProsePosition(p, box.CaretIndex); };
            }
            box.TextChanged += (_, _) =>
            {
                var wasBlank = note.Blank;
                p.Text = box.Text;
                if (Paragraph)
                {
                    ScanParagraphs();
                    ProsePosition(p, box.CaretIndex);
                    RefreshNavigation();
                }
                Dirty();
                if (wasBlank != note.Blank) UpdateCount();
                else if (note.Title.Length == 0) RefreshTitle();
            };
            box.GotKeyboardFocus += (_, _) =>
            {
                if (mini || Paragraph) return;
                int index = note.Rows.IndexOf(p);
                if (index < 0) return;
                int x = note.Rows.FindLastIndex(index, v => Drill ? v.ChildStep : v.TopStep);
                if (x >= 0) note.Index = x;
                RefreshNavigation();
            };
            box.LostKeyboardFocus += (_, _) => StyleText(box, p);
            box.PreviewKeyDown += (_, e) =>
            {
                if (Paragraph && e.Key == Key.Enter)
                {
                    if (Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; NewParagraph(box); }
                    return;
                }
                int index = note.Rows.IndexOf(p);
                if (!IsMemo && p.Kind == "text" && index > 0 && note.Rows[index - 1].Kind == "image" && e.Key == Key.Enter && (Keyboard.Modifiers == ModifierKeys.None || Keyboard.Modifiers == ModifierKeys.Control))
                {
                    e.Handled = true;
                    if (box.Text.Length == 0 && note.Rows.ElementAtOrDefault(index + 1)?.Step == true) { NavigateTo(index + 1); return; }
                    if (box.Text.Length == 0) { Snapshot(); p.Kind = "step"; note.Index = index; Changed(p); }
                    else Split(p, box.CaretIndex);
                    return;
                }
                if (e.Key == Key.Enter && (Keyboard.Modifiers == ModifierKeys.Control || p.Step && Keyboard.Modifiers == ModifierKeys.None)) { e.Handled = true; Split(p, box.CaretIndex); }

                if (e.Key == Key.Back && box.Text.Length == 0 && note.Rows.Count > 1) { e.Handled = true; Delete(p); }
            };
            void Paste(IDataObject data)
            {
                try
                {
                    string plain = data.GetData(DataFormats.UnicodeText) as string ?? "";
                    string html = data.GetData(DataFormats.Html) as string ?? "";
                    var pasted = new List<Part>();
                    if (((!IsMemo && !Paragraph) || plain == "" || html.Contains("<img")) && p.Kind != "code" && html != "" && Regex.IsMatch(html, @"<(ol|img|pre|h[1-6])\b", RegexOptions.IgnoreCase))
                    {
                        try { pasted = Import.Html(html, bitmap => store.Picture(bitmap)); } catch (Exception) { if (plain == "") throw; }
                    }
                    int placeholder = pasted.FindIndex(x => x.Kind == "text" && x.Text.StartsWith("[图片] "));
                    if ((pasted.Count == 0 || placeholder >= 0) && Import.ClipboardPicture(data) is BitmapSource picture)
                    {
                        var part = store.Picture(picture);
                        if (placeholder >= 0) pasted[placeholder] = part; else pasted.Add(part);
                    }
                    if (pasted.Count == 0 && plain != "")
                    {
                        if (Paragraph || IsMemo || p.Kind == "code" || (!plain.Contains('\n') && !plain.Contains('\r') && box.Text.Length > box.SelectionLength && Import.Parse(plain).All(x => !x.Step))) pasted.Add(new(plain));
                        else pasted = Import.Auto(plain);
                    }
                    if (pasted.Count == 0 && html != "") pasted = Import.Html(html, bitmap => store.Picture(bitmap));
                    if (IsMemo || Paragraph) { foreach (var v in pasted) if (v.Step) v.Kind = "text"; }
                    else if (html != "" && pasted.Count > 1) Import.Classify(pasted);
                    if (pasted.Count == 0) { Status("请粘贴文字或截图"); return; }
                    if (pasted.Count == 1 && pasted[0].Kind == "text")
                    {
                        int pos = box.SelectionStart; var str = html == "" && plain != "" ? plain : pasted[0].Text;
                        box.SelectedText = str; box.Select(Math.Min(box.Text.Length, pos + str.Length), 0); if (box.Tag is Action display) display(); return;
                    }
                    Insert(p, box, pasted);
                }
                catch (Exception ex) { if (testing) throw; MessageBox.Show(this, ex.Message, "粘贴未完成"); }
            }
            pasteHandlers[box] = Paste;
            var grid = new Grid(); grid.Children.Add(box); row.Children.Add(grid);
            // Any row with its own deadline shows the chip, not just steps: a memo line is a reminder too.
            if (!Paragraph && !mini && p.Due is { } stepDue) grid.Children.Add(StepDueChip(p, stepDue));
            if (language != "")
            {
                row.Margin = new Thickness(9, 0, 9, 5);
                row.Children.Remove(menu);
                menu.Margin = new Thickness(0, 0, 4, 0);
                menu.VerticalAlignment = VerticalAlignment.Center;
                menu.Content = DrawIcon("grip", Brush("#D2D1CA"), 17);
                box.Tag = menu;
                var codeMenu = Popup();
                Item(codeMenu, "删除代码块", () => Delete(p)); Item(codeMenu, "在下方插入正文", () => { Snapshot(); var x = new Part(); note.Rows.Insert(note.Rows.IndexOf(p) + 1, x); Changed(x); });
                grid.ContextMenu = codeMenu;
            }
            MarkdownEditor(grid, box, p, language);
            if (note.Blank && j == 0)
            {
                var hint = Txt(IsMemo ? "记下想法，或粘贴图片…" : Paragraph ? "输入或粘贴原文，回车换行" : "输入第一步，按回车继续", 13); hint.Foreground = Muted; hint.IsHitTestVisible = false; hint.Margin = Pad(4, 0);
                grid.Children.Add(hint); box.TextChanged += (_, _) => hint.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden;
            }
        }
        UpdateCount();
        var target = scroll;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (scroll != target || library || edge) return;
            scroll.ScrollToVerticalOffset(mini ? 0 : offset);
            var f = focus ?? (note.Blank ? note.Rows.First() : null);
            if (f != null && editors.TryGetValue(f, out var t) && !passing) { t.Focus(); t.CaretIndex = t.Text.Length; t.BringIntoView(); }
        }));
    }
    void StyleText(TextBox box, Part p)
    {
        TextBlock.SetLineHeight(box, IsMemo || Paragraph ? 27 : p.Step ? 23 : 21);
        box.FontSize = p.Step || p.Kind == "head" ? (p.ChildStep || p.Done ? 15 : 16) : p.Kind == "code" ? 13 : IsMemo || Paragraph ? 15 : 14;
        box.FontWeight = (p.Step && !p.ChildStep && !p.Done || p.Kind == "head") ? FontWeights.Medium : FontWeights.Normal;
        box.Foreground = p.Done ? Body : p.Step || p.Kind == "head" ? Ink : Body;
        box.TextDecorations = p.Step && p.Done ? TextDecorations.Strikethrough : null;
        if (p.Kind == "code") box.FontFamily = Mono;
        box.Background = Brushes.Transparent;
    }
    void Insert(Part p, TextBox box, List<Part> input)
    {
        Snapshot(); int i = note.Rows.IndexOf(p); string before = box.Text[..box.SelectionStart], after = box.Text[(box.SelectionStart + box.SelectionLength)..];
        if (input.Count == 1 && input[0].Kind == "image")
        {
            var picture = input[0];
            if (p.Step)
            {
                p.Text = before + after; note.Index = i;
                if (p.Text == "") p.Text = "图片步骤";
                i++;
                after = "";
            }
            else if (before.Length > 0) { p.Text = before; i++; }
            else note.Rows.RemoveAt(i);
            var tail = new Part(after);
            if (Paragraph && p.Original != null)
            {
                if (before.Length == 0) tail.Original = p.Original;
                else
                {
                    int split = Import.Auto(before).Count;
                    tail.Original = p.Original.Skip(split).ToList();
                    p.Original = p.Original.Take(split).ToList();
                }
            }
            note.Rows.Insert(i, picture); note.Rows.Insert(i + 1, tail);
            Changed();
            var current = scroll; var currentRows = rows;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (current != scroll || currentRows != rows || library || edge) return;
                if (editors.TryGetValue(tail, out var next)) { next.Focus(); next.CaretIndex = 0; }
                foreach (DockPanel panel in rows.Children.OfType<DockPanel>())
                    if (panel.Tag == picture) scroll.ScrollToVerticalOffset(Math.Max(0, panel.TranslatePoint(new Point(), rows).Y - 32));
            }));
            return;
        }
        if (before == "") note.Rows.RemoveAt(i); else { p.Text = before; i++; }
        if (after.Length > 0) input.Add(new(after));
        if (input.Last().Kind == "image") input.Add(new());
        if (p.ChildStep || Drill)
        {
            foreach (var v in input) if (v.TopStep) v.Level = 1;
        }
        note.Rows.InsertRange(i, input);
        int next = note.Rows.FindIndex(i, x => x.ChildStep && Drill || x.TopStep && !Drill);
        note.Index = next >= 0 ? next : Math.Max(0, note.Rows.FindLastIndex(i, x => x.ChildStep && Drill || x.TopStep && !Drill));
        var target = input.FirstOrDefault(v => v.Kind != "image");
        if (mini) { Mini(); Dirty(); } else Changed();
        if (target != null && editors.TryGetValue(target, out var box2))
        {
            if (box2.Visibility == Visibility.Visible) { box2.Focus(); box2.CaretIndex = 0; }
        }
    }
    void AppendStep()
    {
        Snapshot();
        if (Drill)
        {
            var (_, end) = DrillChildRange();
            var x = new Part("", "step") { Level = 1 };
            int at = end >= 0 ? end : note.Rows.IndexOf(drillParent!) + 1;
            if (note.Rows.Count == 1 && note.Rows[0].Text == "") note.Rows.Clear();
            note.Rows.Insert(Math.Clamp(at, 0, note.Rows.Count), x);
            note.Index = note.Rows.IndexOf(x);
            Changed(x); return;
        }
        if (note.Rows.Count == 1 && note.Rows[0].Text == "") note.Rows.Clear(); var added = new Part("", "step"); note.Rows.Add(added); note.Index = note.Rows.Count - 1; Changed(added);
    }
    void Split(Part p, int pos)
    {
        Snapshot();
        if (p.Kind == "text" && !IsMemo) p.Kind = "step";
        var x = new Part(p.Text[pos..], "step") { Level = (p.TopStep && Drill) || p.ChildStep ? 1 : 0 }; p.Text = p.Text[..pos]; var i = note.Rows.IndexOf(p) + 1; note.Rows.Insert(i, x); note.Index = i; Changed(x);
    }
    void Delete(Part p)
    {
        int i = note.Rows.IndexOf(p); if (i < 0) return;
        Snapshot();
        if (Drill && p.ChildStep && p.Text == "" && note.Rows.Count > 1)
        {
            note.Rows.RemoveAt(i);
            var (s, e) = DrillChildRange();
            if (s < 0) { LeaveDrill(); return; }
            note.Index = Math.Clamp(i >= s ? i - 1 : i, s, e - 1);
            Changed(note.Rows[note.Index]); return;
        }
        if (Drill && drillParent == p) { note.Rows.RemoveAt(i); LeaveDrill(); return; }
        if (!(Drill && drillParent == p)) note.Rows.RemoveAt(i);
        if (i < note.Index) note.Index--;
        if (p.Kind == "image")
        {
            if (note.Rows.Count > 1 && note.Rows.ElementAtOrDefault(i) is { Kind: "text", Text: "" }) note.Rows.RemoveAt(i);
            Changed(); undoImage = true; Status("已删图 · Ctrl+Z"); return;
        }
        Changed(note.Rows.ElementAtOrDefault(Math.Max(0, i - 1)));
    }
    void Reorder(Part from, Part to)
    {
        if (!note.Rows.Contains(from) || !note.Rows.Contains(to) || from == to) return;
        var list = note.Rows; int i = list.IndexOf(from), j = list.IndexOf(to);
        if (from.ChildStep && to.TopStep) return;
        if (from.TopStep && to.ChildStep) return;
        int end = from.TopStep ? list.FindIndex(i + 1, x => !x.ChildStep) : from.ChildStep ? list.FindIndex(i + 1, x => !x.ChildStep) : i + 1; if (end < 0) end = list.Count;
        if (j >= i && j < end) return;
        if (j > i) { if (from.Step && to.TopStep) { j = list.FindIndex(j + 1, x => !x.ChildStep); if (j < 0) j = list.Count; } else if (from.ChildStep && to.ChildStep) { j = list.FindLastIndex(j, x => x.ChildStep) + 1; } else j++; }
        Snapshot(); var moving = list.GetRange(i, end - i); list.RemoveRange(i, end - i); list.InsertRange(j > i ? j - moving.Count : j, moving); Changed();
    }
    static ContextMenu Popup(FrameworkElement? target = null) => new() { Style = Look("PopupMenu"), PlacementTarget = target };
    static void Item(ContextMenu menu, string label, Action action)
    {
        var parts = Regex.Split(label, @"\s{2,}");
        var item = new MenuItem { Header = parts[0], InputGestureText = parts.ElementAtOrDefault(1) ?? "" };
        if (label.StartsWith("删除")) item.Foreground = Tone("Danger");
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }
    void PartMenu(Button b, Part p)
    {
        int i = note.Rows.IndexOf(p); var m = Popup(b);
        if (p.TopStep && CanAnalyze && Ready) Item(m, "AI 细化", () => OpenAnalysis(p));
        if (p.Step || p.Due.HasValue)
        {
            Item(m, p.Due is { } planned ? "本行截止： " + planned.ToString("M月d日 HH:mm") : "设置本行截止时间…", () => QuickStepDue(p));
            if (p.Due.HasValue) Item(m, "清除本行截止时间", () => { Snapshot(); p.Due = null; p.DueDone = false; Changed(); Flush(); });
        }
        if (p.Kind != "image")
        {
            if (!Paragraph) Item(m, p.Step ? "取消步骤标记 / 并入上一段" : "标记为步骤", () => { Snapshot(); p.Kind = p.Step ? "text" : "step"; p.Done = false; Changed(); });
            if (!Paragraph) Item(m, "在光标处分成两步  Ctrl+Enter", () => Split(p, editors[p].CaretIndex));
            if (!Paragraph && p.Step && p.ChildStep) Item(m, "升为主步骤  Shift+Tab", () => Promote(p));
            if (!Paragraph && p.TopStep) Item(m, "降为子步骤  Tab", () => Demote(p));
            if (!Paragraph && p.TopStep && p.Level == 0 && note.Rows.IndexOf(p) + 1 < note.Rows.Count && note.Rows[note.Rows.IndexOf(p) + 1].ChildStep) Item(m, "进入子步骤", () => EnterDrill(p));
            Item(m, "复制本段", () => { try { Clipboard.SetText(p.Text); } catch (Exception) { Status("剪贴板忙，请重试"); } });
            if (!Paragraph) Item(m, p.Kind == "code" ? "作为普通文字" : "作为代码块", () => { Snapshot(); p.Kind = p.Kind == "code" ? "text" : "code"; p.Done = false; Changed(); });
        }
        Item(m, "在下方插入正文", () => { Snapshot(); var x = new Part(); note.Rows.Insert(i + 1, x); Changed(x); });
        if (i > 0) Item(m, "上移一段", () => { Snapshot(); note.Rows.RemoveAt(i); note.Rows.Insert(i - 1, p); Changed(); });
        if (i < note.Rows.Count - 1) Item(m, "下移一段", () => { Snapshot(); note.Rows.RemoveAt(i); note.Rows.Insert(i + 1, p); Changed(); });
        Item(m, "删除本段", () => Delete(p)); m.IsOpen = true;
    }
    void More(FrameworkElement b)
    {
        var menu = Popup(b);
        Item(menu, "AI 设置", AiSettings);
        if (CanAnalyze)
        {
            if (Ready && note.AiOriginal == null) Item(menu, "AI 分析", () => OpenAnalysis());
            if (note.AiOriginal != null) Item(menu, "查看原文", () => OpenAnalysis(original: true));
            if (note.Previous != null) Item(menu, "恢复上一版", RestoreChecklist);
            menu.Items.Add(new Separator());
        }
        Item(menu, "新建步骤    Ctrl + N", NewNote);
        Item(menu, "新建备忘录    Ctrl + M", NewMemo);
        if (!library)
        {
            menu.Items.Add(new Separator());
            Item(menu, note.Due.HasValue ? "修改截止日期…" : "设置截止日期…", () => DueMenu(b, note));
            if (note.Due.HasValue) Item(menu, "清除截止日期", () => SetDue(note, null));
            Item(menu, "提醒与日历…", ReminderSettings);
        }
        if (!library && !note.Blank) Item(menu, IsMemo ? "复制为步骤草稿" : "复制为备忘录", DuplicateAs);
        menu.Items.Add(new Separator());
        Item(menu, "切换主题    " + Appearance.FromId(prefs.Theme).Name, () =>
            Dispatcher.InvokeAsync(() => ThemeMenu(b).IsOpen = true));
        Item(menu, "调整大小", Sizes);
        Item(menu, "贴边收纳", DockEdge);
        if (!mini && !library) Item(menu, clean ? "显示工具栏" : "隐藏工具栏", ToggleToolbar);
        if (!library) Item(menu, mini ? "展开全文" : "极简模式", Mini);
        Item(menu, "鼠标穿透    Alt + " + prefs.PassKey, Pass);
        if (library) { Item(menu, "快捷键设置", KeysDialog); Item(menu, "退出 StepNote", Close); menu.IsOpen = true; return; }
        menu.Items.Add(new Separator());
        Item(menu, "添加截图或图片文件", () =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
            if (dlg.ShowDialog(this) == true) try
                {
                    using var f = File.OpenRead(dlg.FileName); var pic = store.Picture(Import.Decode(f)); Snapshot(); note.Rows.Add(pic); var t = new Part(); note.Rows.Add(t); Changed(t);
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message); }
        });
        Item(menu, "撤销上次结构调整", Undo);
        Item(menu, "找回旧版空白截图…", () =>
        {
            if (!Flush()) return;
            var keys = store.DetachedScreenshots();
            if (keys.Count == 0) { Status("没有可找回的截图"); return; }
            if (MessageBox.Show(this, $"找到 {keys.Count} 张未关联笔记的旧版空白截图，可能包含之前移除的图片。要将它们放入一条新备忘录吗？", "找回旧截图", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            var restored = new Note { Type = "备忘录", Title = "找回的截图", Rows = keys.Select(k => new Part(k, "image")).ToList() };
            restored.Rows.Add(new()); Open(restored); Flush();
        });
        if (!Paragraph) Item(menu, "按行分步", MakeList);
        if (!Paragraph) Item(menu, "将正文按编号重新分步", () =>
        {
            Snapshot(); note.Rows = note.Rows.SelectMany<Part, Part>(p => p.Kind == "text" && p.Text.Trim() != "" ? Import.Parse(p.Text) : new List<Part> { p }).ToList(); Changed();
        });
        if (!IsMemo && note.Type != "模板") Item(menu, note.Finished ? "继续任务" : "结束并归档", () => { note.Finished = !note.Finished; Dirty(); Flush(); Status(note.Finished ? "已结束" : "已恢复"); });
        Item(menu, "立即保存  Ctrl+S", () => Flush()); Item(menu, "快捷键设置", KeysDialog);
        Item(menu, "退出 StepNote", Close); menu.IsOpen = true;
    }
}
