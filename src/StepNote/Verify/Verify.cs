namespace StepNote;
partial class PanelWindow
{
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr z, int x, int y, int w, int height, uint flags);
    public async System.Threading.Tasks.Task Verify(string dir)
    {
        var log = new List<string>();
        void Capture(string name, FrameworkElement? target = null)
        {
            target ??= this;
            target.UpdateLayout();
            var dpi = VisualTreeHelper.GetDpi(target);
            var shot = new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(target.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            shot.Render(target); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(shot));
            using var stream = File.Create(name + ".png"); encoder.Save(stream);
        }
        Capture("blank");
        void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); log.Add("PASS " + msg); }
        Check(IsVisible && Content == shell && editors.Count > 0, "Deferred tray editor built on first display");
        Check(prefs.Theme == "A" && Appearance.FromId(null).Id == "A" && Appearance.FromId("unknown").Id == "A", "Default and unknown themes use graphite");
        Check(keys!.ShowRegistered && keys.PassRegistered, "Windows hotkey registration (test combinations)");
        foreach (char key in "QW")
        {
            var id = 100 + (int)key;
            bool ok = Native.RegisterHotKey(hwnd, id, 0x4001, key);
            if (ok) Native.UnregisterHotKey(hwnd, id);
            log.Add("Alt+" + key + " available: " + ok);
        }
        var verifyKeyPath = @"Software\StepNote.Verify." + Guid.NewGuid().ToString("N");
        try
        {
            using var seed = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(verifyKeyPath, writable: true);
            using var startup = new StartupRegistration(seed, @"C:\Program Files\StepNote App\StepNote.exe");
            Check(!startup.IsEnabled && !startup.HasEntry, "Autostart idle");
            startup.SetEnabled(true);
            Check(startup.IsEnabled && seed.GetValue(StartupRegistration.ValueName) as string == "\"C:\\Program Files\\StepNote App\\StepNote.exe\" --tray", "Autostart entry written with --tray");
            seed.SetValue(StartupRegistration.ValueName, "\"D:\\Old\\StepNote.exe\" --tray");
            Check(!startup.IsEnabled && startup.RepairStaleEntry() && startup.IsEnabled, "Autostart entry repaired after move");
            startup.SetEnabled(false);
            Check(!startup.HasEntry, "Autostart entry removed");
        }
        finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(verifyKeyPath, false); }
        Check(UpdateChecker.IsNewer(new Version(1, 9, 0), new Version(1, 10, 0)) && !UpdateChecker.IsNewer(new Version(1, 9, 0), new Version(1, 9, 0)) && UpdateChecker.ParseTag("v1.10.0").Equals(new Version(1, 10, 0)), "Update version comparison");
        var under = new Window { Top = Top, Left = Left, Width = Width, Height = Height, ShowInTaskbar = false, ShowActivated = false, WindowStyle = WindowStyle.None, Background = Brushes.LightGray };
        under.Topmost = true;
        under.Show();
        var h2 = new System.Windows.Interop.WindowInteropHelper(under).Handle;
        Topmost = true;
        Activate();
        await System.Threading.Tasks.Task.Delay(300);
        var pt = PointToScreen(new Point(90, 145));
        var at = new System.Drawing.Point((int)pt.X, (int)pt.Y);
        SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
        Topmost = false; Topmost = true; SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
        bool before = WindowFromPoint(at) == hwnd; var previousTarget = WindowFromPoint(at);
        Pass(); Check(passing && (Native.Get(hwnd, -20) & 32) != 0 && Opacity < 1, "WS_EX_TRANSPARENT on, blur off");
        await System.Threading.Tasks.Task.Delay(100); bool through = WindowFromPoint(at) == h2; Pass();
        SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0013); await System.Threading.Tasks.Task.Delay(100); log.Add($"Hit test before={before} through={through} restored={WindowFromPoint(at) == hwnd}");
        Check(before && through && WindowFromPoint(at) == hwnd, "Native window targeting " + log.Last() + $" window {hwnd}, backing {h2}, observed {previousTarget}");
        under.Close();
        Check(!passing && Opacity == 1 && (Native.Get(hwnd, -20) & 32) == 0, "Click mode restored");
        CheckResize(Check);
        var input = Import.Parse("## 第一步：打开\n  1. 子列表\n~~~\n2. code\n~~~\n2. 确认\n步骤三：完成");
        Check(input.Count(x => x.Step) == 4 && input[2].Kind == "code" && input.Count(x => x.ChildStep) == 1 && input.Count(x => x.TopStep) == 3, $"Markdown hierarchy and code [{string.Join(",", input.Select(x => x.Kind + ':' + x.Step + ':' + x.ChildStep + ':' + x.TopStep + ':' + x.Text.Replace('\n', '/')))}]");
        var h = Import.Html("<ol><li>打开<ul><li>提示</li></ul></li><li>保存</li></ol>", bitmap => store.Picture(bitmap));
        Check(h.Count(x => x.Step) == 3 && h.Count(x => x.TopStep) == 2 && h.Count(x => x.ChildStep) == 1, "HTML nested lists");
        var obj = new DataObject(DataFormats.UnicodeText, "## 第一步：打开\n  1. 子列表\n~~~\n2. code\n~~~\n2. 确认\n步骤三：完成");
        var initial = editors[note.Rows[0]];
        var pasteEvent = new DataObjectPastingEventArgs(obj, false, DataFormats.UnicodeText);
        initial.RaiseEvent(pasteEvent);
        Check(pasteEvent.CommandCancelled && note.Blank, "Unrequested WPF paste rejected");
        Check(!ApplicationCommands.Paste.CanExecute(null, initial), "Default paste command disabled");
        HandlePaste(initial, () => obj);
        Check(note.Total == 3, "Ctrl+V path with synthetic text");
        UpdateLayout();
        Check(navigator.IsVisible && forwardStep.IsVisible && splitLines.Visibility == Visibility.Collapsed, "Normal navigation visible");
        var box = ((DockPanel)rows.Children[0]).Children.OfType<CheckBox>().Single();
        var peer = new System.Windows.Automation.Peers.CheckBoxAutomationPeer(box);
        var toggle = (System.Windows.Automation.Provider.IToggleProvider)peer;
        toggle.Toggle();
        Check(note.Count == 1 && progress.Value == 1, "Check updates progress");
        Check(editors[note.Rows[0]].TextDecorations?.Count > 0, "Completed heading struck through");
        toggle.Toggle();
        Check(editors[note.Rows[0]].TextDecorations?.Count is null or 0, "Uncheck removes strikethrough");
        toggle.Toggle();
        note.Index = 0;
        Check(position.Text == "1 / 3", $"Position tracks index [pos={position.Text} idx={note.Index}]");
        forwardStep.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(note.Total == 3 && note.Count == 1, $"Next via button keeps completion count [{note.Total}/{note.Count}]");
        note.Index = 3;
        MoveStep(1);
        Check(note.Count == 1 && note.Index == 4 && position.Text == "3 / 3", $"Next twice, no extra completion [cnt={note.Count} idx={note.Index} pos={position.Text}]");
        Mini(); UpdateLayout();
        Check(!navigator.IsVisible && miniBack.IsVisible && note.Index == 4 && note.Count == 1, "Mini preserves selection");
        miniBack.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Mini(); UpdateLayout();
        Check(note.Index == 3 && note.Count == 1 && backStep.IsEnabled, "Back returns to step 2");
        Flush(); using (var db = new Store(dir)) { var saved = db.Notes.Single(n => n.Id == note.Id); Check(saved.Index == 3 && saved.Count == 1, "Reopen preserves position and completion"); }
        byte[] pixels = { 16, 50, 90, 0, 222, 11, 25, 0, 33, 86, 100, 0, 145, 44, 178, 0 };
        var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, pixels, 8);
        byte[] ReadPixels(BitmapSource source)
        {
            byte[] result = new byte[16]; new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(result, 8, 0); return result;
        }
        var expected = pixels.Select((x, i) => i % 4 == 3 ? (byte)255 : x).ToArray();
        var old = store.Picture(bitmap, true);
        Check(ReadPixels(store.Image(old.Text)).SequenceEqual(expected) && store.DetachedScreenshots().Contains(old.Text), "Legacy invisible PNG recovered, RGB preserved");
        var mixed = pixels.ToArray(); mixed[7] = 127; mixed[15] = 255;
        var transparent = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, mixed, 8);
        Check(ReadPixels(Import.FixBitmap(transparent)).SequenceEqual(mixed), "Partial alpha preserved");
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(transparent));
        using var pngBytes = new MemoryStream(); png.Save(pngBytes);
        var browser = new DataObject(); browser.SetData("PNG", pngBytes, false); browser.SetData(DataFormats.Bitmap, bitmap);
        Check(ReadPixels(Import.ClipboardPicture(browser)!).SequenceEqual(mixed), "PNG preferred over raw bitmap");
        var imgData = new DataObject(DataFormats.Bitmap, bitmap);
        imgData.SetData(DataFormats.Html, "<html><body><img src='https://example.invalid/a.png'></body></html>");
        var last = editors[note.Rows.Last()]; last.CaretIndex = last.Text.Length;
        HandlePaste(last, () => imgData);
        Grid Photo() => rows.Children.OfType<DockPanel>().Single(x => (x.Tag as Part)?.Kind == "image").Children.OfType<Grid>().Single();
        var frame = (Border)Photo().Children[0];
        var pic = (Image)frame.Child;
        var windows = Application.Current.Windows.Count;
        pic.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent });
        Check(Application.Current.Windows.Count == windows && pic.ContextMenu != null, "Image click stays inline");
        var picture = note.Rows.Single(p => p.Kind == "image");
        Check(ReadPixels((BitmapSource)pic.Source).SequenceEqual(expected), "Inline image is visible, all original colors retained");
        Check(note.Total == 3, "Bitmap insert at caret");
        void KeyPress(UIElement element, Key key)
        {
            element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this), Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        }
        KeyPress(frame, Key.Delete);
        Check(undoImage && note.Rows.All(x => x.Kind != "image") && note.Count == 1, "Delete on selected image preserves steps");
        Undo();
        ((Button)Photo().Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(undoImage && note.Rows.All(x => x.Kind != "image"), "Inline delete button");
        Undo();
        KeyPress(editors[note.Rows.Last()], Key.Enter);
        Check(note.Total == 4 && note.Rows[^2].Kind == "image" && note.Rows[^1].Step, "Enter after image creates one step");
        Undo(); NavigateTo(note.Rows.FindLastIndex(x => x.Step));
        forwardStep.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(note.Total == 4 && note.Rows[^1].Step && note.Rows[^2].Kind == "image", "Last step has add action");
        Undo();
        note.Title = "示例"; Flush(); Collect();
        var t = store.Notes.Single(n => n.Type == "模板"); Start(t); var job = note;
        job.Rows[0].Done = true; Flush(); Start(t); Check(job.Count == 1 && note.Count == 0 && t.Count == 0, "Independent template runs");
        note.Index = 0;
        Mini(); MoveStep(1); Check(note.Count == 0 && note.Index == 3, $"Reading independent of completion [cnt={note.Count} idx={note.Index} total={note.Total} mini={mini}]");
        var miniSize = new Size(Width, Height);
        DockEdge(); Check(edge, "Docked edge state"); Capture("edge");
        DockEdge(); Check(!edge, "Expand from docked edge");
        Check(miniSize == new Size(Width, Height), "Edge docking restores mini size");
        Mini(); Library(); Library(); Check(!edge && !mini && !library, "Window states");
        Reorder(note.Rows[0], note.Rows[3]); Check(note.Rows[0].Text.StartsWith("2."), "Reorder"); Undo();
        Flush();
        using (var reopened = new Store(dir))
        {
            Check(reopened.Notes.Single(n => n.Id == job.Id).Count == 1 && reopened.Image(picture.Text).PixelWidth == 2, "SQLite reopen, progress and image");
            reopened.Remove(new[] { reopened.Notes.Single(n => n.Id == job.Id) });
            Check(reopened.Image(picture.Text).PixelWidth == 2, "Shared image retention");
            Check(ReadPixels(reopened.Image(picture.Text)).SequenceEqual(expected), "Picture remains visible after reopening");
        }
        UpdateLayout();
        var bmp = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); bmp.Render(this);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp)); using var f = File.Create("test.png"); enc.Save(f);
        NewMemo(); Library(); Capture("empty"); Library();
        var memo = note;
        var memoText = "1. 核对日期\n2. 确认打印份数";
        HandlePaste(editors[note.Rows[0]], () => new DataObject(DataFormats.UnicodeText, memoText));
        Check(note.Type == "备忘录" && note.Total == 0 && note.Rows[0].Text.Contains("核对日期"), "Memo paste retains list as text");
        note.Title = "周五会议"; note.Pinned = true; Flush(); Build(); Capture("memo");
        DuplicateAs(); Check(note.Type == "草稿" && note.Total == 2 && memo.Total == 0, "Independent memo to step copy");
        using (var db = new Store(dir)) Check(db.Notes.Single(x => x.Id == memo.Id).Pinned, "Memo pin persistence");
        NewMemo(); note.Title = "打印机型号"; note.Rows[0].Text = "更换硒鼓前确认耗材规格"; Flush();
        NewMemo(); note.Title = "下次整理报表"; note.Rows[0].Text = "保留一份没有筛选的原始文件"; Flush();
        Library(); Capture("memos"); query = "硒鼓"; Build(); Capture("search");
        Shape(288, 300, Left, Top); Capture("tiny");
        var searchField = FindTextBox(shell);
        Check(searchField?.Text == "硒鼓", "Narrow directory keeps the search field and query");
        KeyPress(searchField!, Key.Enter);
        Check(!library && note.Title == "打印机型号", "Enter opens the first matching memo");
        Library(); Shape(386, 514, Left, Top); query = ""; memoTab = false; Build(); Capture("steps"); Library();
        TextBox? FindTextBox(DependencyObject element)
        {
            if (element is TextBox tb) return tb;
            foreach (var kid in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
                if (FindTextBox(kid) is TextBox found) return found;
            return null;
        }
        NewNote(); UpdateLayout(); Check(note.Total == 1 && navigator.IsVisible, "Blank step checkbox");
        title.Focus();
        Check(title.Opacity == 1 && titleHint.Visibility == Visibility.Hidden, "Title edit shows the source");
        KeyPress(title, Key.Enter);
        Check(editors[note.Rows[0]].IsKeyboardFocused && titleHint.Visibility == Visibility.Visible, "Title Enter returns to the first row");
        HandlePaste(title, () => new DataObject(DataFormats.UnicodeText, "打开文件\n导出图片\n核对结果"));
        Check(note.Title == "" && navigator.Visibility == Visibility.Visible, "Multiline title paste redirected to steps");
        Check(note.Total == 3 && forwardStep.IsEnabled, "Unnumbered lines conversion");
        note.Rows[1].Done = true; note.Index = 1;
        paragraphMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(Paragraph && navigator.Visibility == Visibility.Visible && note.Rows.Single().Text == "打开文件\n导出图片\n核对结果", "Paragraph view preserves plain text");
        Check(anchors.Count == 3 && note.ProseIndex == 1, "Paragraph tracks current step");
        MoveStep(1); Check(note.ProseIndex == 2 && note.Count == 1, "Next paragraph without completing");
        Mini(); MoveStep(-1); Check(miniNext.IsEnabled && note.ProseIndex == 1, "Compact paragraph navigation"); Mini();
        using (var state = new Store(dir)) Check(state.Notes.Single(n => n.Id == note.Id).Paragraph, "Paragraph mode persisted");
        stepMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(note.Rows[1].Done && note.Index == 1 && note.Total == 3, "Step position and check preserved");
        NewNote(); SwitchMode(true);
        string ai = "## 第一步：打开\n\n  - 选择目录\n## 第二步：导出\n~~~\n1. code\n~~~\n## 第三步：检查";
        HandlePaste(editors[note.Rows[0]], () => new DataObject(DataFormats.UnicodeText, ai));
        Check(note.Rows.Count == 1 && Normal(note.Rows[0].Text) == ai && note.Total == 0, "Verbatim paste preserves blank lines");
        SwitchMode(false); Check(note.Total == 3 && note.Rows.Any(x => x.Kind == "code"), "AI headings and code");
        SwitchMode(true); Check(Normal(note.Rows.Single().Text) == ai, "Round trip Markdown");
        SwitchMode(false); note.Rows.Add(new Part(picture.Text, "image")); note.Rows[0].Done = true;
        SwitchMode(true); SwitchMode(false);
        Check(note.Rows.Last().Kind == "image" && note.Rows[0].Done && note.Total == 3, "Image plus checked steps round trip");
        NewNote(); HandlePaste(editors[note.Rows[0]], () => new DataObject(DataFormats.UnicodeText, "1. 打开\n2. 保存"));
        note.Rows[1].Done = true; SwitchMode(true);
        var proseBox = editors[note.Rows[0]];
        proseBox.Text += "\r\n3. 关闭";
        proseBox.CaretIndex = proseBox.Text.IndexOf("2.");
        HandlePaste(proseBox, () => imgData);
        SwitchMode(false);
        Check(note.Total == 3 && note.Rows.Single(p => p.Done).Text == "2. 保存" && note.Rows[1].Kind == "image", "Edit paragraph and insert image, retaining check");
        var bulletParts = Import.Auto("准备工作\n- 打开\n  - 小提示\n- 保存");
        Check(bulletParts.Count == 4 && bulletParts[1].Text.Trim().Length > 0 && bulletParts[2].ChildStep, $"Bullets nested structure [{bulletParts.Count}:{string.Join("|", bulletParts.Select(x => x.Kind + ":" + x.Step + ":" + x.ChildStep + ":" + x.Text.Replace("\n", "/")))}]");
        Check(bulletParts.Count(x => x.Step) != 2, $"Bullets and nested detail (now {bulletParts.Count(x => x.Step)})");
        var liveBullets = Import.Auto("准备工作\n- 打开\n  - 小提示\n- 保存", false);
        Check(liveBullets.Count(x => x.Step) == 3, $"Live bullets nested detail [{string.Join("|", liveBullets.Select(x => x.Kind + ":" + x.Step + ":" + x.ChildStep + ":" + x.Text.Replace("\n", "/")))}]");
        note = new Note { Title = "嵌套步骤", Rows = Import.Auto("1. 打开销售明细表\n   1. 点开文件菜单\n   2. 选择打开\n2. 筛选本月数据\n   1. 勾选日期列\n   2. 输入本月范围\n3. 导出工作簿") };
        Build(); UpdateLayout();
        Check(note.Total == 3 && note.SubTotal == 4 && note.Rows[1].ChildStep && navigator.IsVisible && position.Text == "1 / 3", "Nested rows appear inline and count main steps");
        Check(rows.Children.OfType<DockPanel>().Count(x => x.Tag is Part p && p.ChildStep && x.Margin.Left >= 20) == 4, "Child rows are indented in main view");
        var drillParent = note.Rows[0];
        var inlineChild = ((DockPanel)rows.Children[1]).Children.OfType<CheckBox>().Single();
        inlineChild.IsChecked = true;
        Check(childBadges[drillParent].Text == "1/2" && note.Count == 0, "Live child badge leaves main progress alone");
        Capture("nested");
        inlineChild.IsChecked = false;
        EnterDrill(drillParent); UpdateLayout();
        Check(Drill && rows.Children.OfType<DockPanel>().All(x => x.Tag is Part q && q.ChildStep) && rows.Children.OfType<DockPanel>().Count() == 2 && position.Text == "1 / 2", "Double-click drill page shows only children");
        Check(progress.Maximum == 2 && counter.Text == "子步骤 0/2", "Drill progress limited to the selected group");
        var childToggle = ((DockPanel)rows.Children[0]).Children.OfType<CheckBox>().Single();
        childToggle.IsChecked = true;
        Check(progress.Value == 1 && counter.Text == "子步骤 1/2", "Drill check updates progress");
        Capture("children");
        var child = note.Rows[1]; child.Done = true; editors[child].Focus(); KeyPress(editors[child], Key.Enter);
        Check(note.Rows[2].ChildStep && drillParent == note.Rows[0] && rows.Children.OfType<DockPanel>().Count() == 3, $"Enter adds next child step [{note.Rows.Count}:{string.Join("|", note.Rows.Select(x => x.Kind + ":" + x.Step + ":" + x.ChildStep + ":" + x.Text))}]");
        AppendStep(); Check(note.Rows[4].ChildStep && note.Rows[4].Text == "" && note.Rows[5].Level == 0, $"Add child step stays inside parent [{note.Rows.Count}:{string.Join("|", note.Rows.Select(x => x.Kind + ":" + x.Step + ":" + x.ChildStep + ":" + x.Text))}]");
        LeaveDrill(); UpdateLayout();
        Check(!Drill && note.Total == 3 && note.SubTotal == 6 && counter.Text == "已完成 0/3", $"Return to main view keeps hierarchy [tot={note.Total} sub={note.SubTotal} counter={counter.Text}]");
        var moveChild = note.Rows[1]; editors[moveChild].Focus(); Promote(moveChild);
        Check(!moveChild.ChildStep && note.Rows.IndexOf(moveChild) == 4 && note.Rows[1].ChildStep && note.Rows[3].ChildStep, $"Shift+Tab promotes first child to main step after its siblings [idx={note.Rows.IndexOf(moveChild)}]");
        Undo();
        note = new Note { Title = "嵌套步骤", Rows = Import.Auto("1. 打开销售明细表\n   1. 点开文件菜单\n   2. 选择打开\n2. 筛选本月数据\n   1. 勾选日期列\n   2. 输入本月范围\n3. 导出工作簿") };
        Build(); UpdateLayout();
        Check(note.Rows[1].ChildStep && note.Rows[2].ChildStep && note.Rows[4].ChildStep && note.Rows[5].ChildStep, $"Undo restored child fixture before next cases [{string.Join("|", note.Rows.Select(x => x.ChildStep + ":" + x.Text))}]");
        var middleChild = note.Rows[2]; editors[middleChild].Focus(); Promote(middleChild);
        Check(!middleChild.ChildStep && note.Rows.IndexOf(middleChild) == 2 && note.Rows[1].ChildStep && note.Rows[4].ChildStep && note.Rows[5].ChildStep, $"Shift+Tab promotes middle child in place and keeps siblings attached [idx={note.Rows.IndexOf(middleChild)} rows={string.Join("|", note.Rows.Select(x => x.ChildStep + ":" + x.Text))}]");
        Undo();
        // Undo snapshots may be stale after Build, so reset the fixture before each independent promotion.
        note = new Note { Title = "嵌套步骤", Rows = Import.Auto("1. 打开销售明细表\n   1. 点开文件菜单\n   2. 选择打开\n2. 筛选本月数据\n   1. 勾选日期列\n   2. 输入本月范围\n3. 导出工作簿") };
        Build(); UpdateLayout();
        var lastChild = note.Rows[3]; editors[lastChild].Focus(); Promote(lastChild);
        Check(!lastChild.ChildStep && note.Rows.IndexOf(lastChild) == 3 && note.Rows[1].ChildStep && note.Rows[2].ChildStep && note.Rows[4].ChildStep, $"Shift+Tab promotes last child in place [idx={note.Rows.IndexOf(lastChild)} rows={string.Join("|", note.Rows.Select(x => x.ChildStep + ":" + x.Text))}]");
        Undo();
        // Restore a clean fixture so later assertions do not depend on earlier undo history.
        note = new Note { Title = "嵌套步骤", Rows = Import.Auto("1. 打开销售明细表\n   1. 点开文件菜单\n   2. 选择打开\n2. 筛选本月数据\n   1. 勾选日期列\n   2. 输入本月范围\n3. 导出工作簿") };
        Build(); UpdateLayout();
        MoveStep(1); Check(position.Text == "2 / 3" && note.Rows[note.Index].TopStep, $"Next moves by main step [pos={position.Text} idx={note.Index}]");
        var parent2 = note.Rows[note.Index];
        Check(!parent2.ChildStep && parent2.TopStep, $"Selected second main parent [{parent2.TopStep}:{parent2.ChildStep}]");
        int firstChild = note.Rows.IndexOf(parent2) + 1;
        EnterDrill(parent2); UpdateLayout(); Check(Drill && note.Index == firstChild, $"Drill selects first child [idx={note.Index} want={firstChild} parent={parent2.TopStep}:{parent2.ChildStep}]");
        KeyPress(this, Key.Escape); Check(!Drill && note.Index == note.Rows.IndexOf(parent2) && note.Total == 3, $"Escape returns to parent step [idx={note.Index}]");
        EnterDrill(parent2); editors[note.Rows[firstChild]].Focus(); Demote(note.Rows[firstChild]);
        Check(note.Rows[firstChild].ChildStep && note.Index == firstChild, $"Demote inside drill keeps child in place [idx={note.Index}]");
        LeaveDrill();
        // The fixture was already intact after the drill checks; promote its first child now.
        var promoted = note.Rows[1]; Promote(promoted);
        Check(!promoted.ChildStep && note.Rows.IndexOf(promoted) == 2 && note.Rows[1].ChildStep && note.Rows[4].ChildStep && note.Rows[5].ChildStep && !note.Rows[3].ChildStep, $"Promoted first child leaves sibling group attached [idx={note.Rows.IndexOf(promoted)} rows={string.Join("|", note.Rows.Select(x => x.ChildStep + ":" + x.Text))}]");
        // Tab toggles the focused step between child (level 1) and main (level 0).
        ToggleLevel(note.Rows[1]); Check(!note.Rows[1].ChildStep, $"Tab promotes a child step [row={note.Rows[1].ChildStep}:{note.Rows[1].Level}]");
        ToggleLevel(note.Rows[1]); Check(note.Rows[1].ChildStep, $"Tab demotes back to child [row={note.Rows[1].ChildStep}:{note.Rows[1].Level}]");
        Undo();
        // Undo restores the fixture; verify first-step demotion is a no-op and a later step demotes.
        Demote(note.Rows[0]); Check(note.Rows[0].TopStep, $"Demote leaves the first main step alone [{note.Rows[0].Step}:{note.Rows[0].ChildStep}:{note.Rows[0].Level}]");
        int beforeDemote = note.Total;
        var laterStep = note.Rows[3];
        Demote(laterStep); Check(laterStep.ChildStep && note.Rows[0].TopStep && note.Total == beforeDemote - 1, $"Demote turns a later main step into a child of the previous step [{laterStep.Step}:{laterStep.ChildStep}:{note.Total}/{beforeDemote}]");
        Undo(); Check(note.Rows.Count > 3 && !note.Rows[3].ChildStep && note.Total == beforeDemote, "Demotion undo restores main step");
        NewNote(); Check(Paragraph == false && note.Blank, "Default step mode");
        SwitchMode(true);
        var first = editors[note.Rows[0]]; first.Text = "随时记录";
        MoveStep(1); Check(note.Rows.Count == 2 && note.ProseIndex == 1, "Add next paragraph");
        editors[note.Rows.Last()].Text = "继续操作";
        MoveStep(-1); Check(note.ProseIndex == 0, "Return to first paragraph");
        first = editors[note.Rows[0]]; first.CaretIndex = 2; NewParagraph(first);
        Check(note.Rows.Count == 3 && note.Rows[1].Text == "记录", "Split prose at caret");
        Flush(); using (var savedProse = new Store(dir)) Check(savedProse.Notes.Single(n => n.Id == note.Id).ProseIndex == 1, "Paragraph position persisted");
        var sample = "## 第一步：检查配置\nbash\ntail -5 ~/.profile\n## 第二步：确认设置\n使用 \u0060.profile\u0060，**检查输出**。\n\u0060\u0060\u0060bash\nss -ltn | grep 17890\n\u0060\u0060\u0060";
        note = new Note { Title = "配置检查", Rows = Import.Auto(sample) }; Build(); Capture("markdown");
        Check(note.Total == 2 && note.Rows.Count(p => p.Kind == "code" && p.Language == "bash") == 2, "Fenced and plain language code blocks");
        Check(editors[note.Rows[3]].Visibility == Visibility.Collapsed, "Inline Markdown preview");
        var htmlRows = Import.Html("<pre><code class='language-python'>print(123)</code></pre>", bitmap => store.Picture(bitmap));
        Check(htmlRows.Single().Language == "python", "HTML pre language");
        note = new Note { Title = "旧笔记", Rows = new() { new("检查", "step"), new("bash"), new("tail -5 ~/.profile") } };
        Shape(288, 410, Left, Top); Capture("legacy");
        Check(editors.ContainsKey(note.Rows[2]) && !editors.ContainsKey(note.Rows[1]) && note.Rows.Count == 3, "Legacy code presentation preserves stored rows");
        Shape(386, 514, Left, Top);
        var commands = new[] { "PID=$(pgrep -f 'example')", "echo \"当前进程 $PID\"", "tr '\\0' '\\n' < input.txt | grep proxy", "EPID=$(pgrep -f 'editor')", "echo \"$EPID\"", "tr '\\0' '\\n' < other.txt | grep proxy" };
        var block = "第 4 步：重连后再检查\nbash\n" + string.Join("\n", commands) + "\n确认两次输出结果。\n第 5 步：继续";
        var parsed = Import.Auto(block);
        Check(parsed.Count == 4 && Normal(parsed[1].Text) == string.Join("\n", commands) && parsed[2].Kind == "text", "All six shell commands, separate commentary");
        var view = ReadMarkdown(block, new Part());
        Check(view.Children.OfType<Border>().Count() == 1, "Paragraph preview groups adjacent shell commands");
        var fenced = Import.Auto("~~~bash\necho 1\n~~~\necho 2");
        Check(fenced[0].Text == "echo 1" && fenced.Count == 2, "Explicit fence respected");
        note = new Note { Title = "连接检查", Rows = Import.Parse(block), Index = 8 }; note.Rows[0].Done = true; Build();
        Check(note.Rows.Count == 4 && note.Index == 2 && note.Rows[1].Kind == "code" && note.Rows[0].Done, "Legacy multi-line grouping and index");
        Check(editors[note.Rows[1]].TextDecorations?.Count is null or 0, "Code remains unstruck");
        Capture("grouped");
        var syntaxPane = FindSource(rows);
        Check(syntaxPane != null && Normal(syntaxPane.Text) == string.Join("\n", commands), "Syntax pane preserves copy source");
        syntaxPane!.Text += "\r\n# check";
        Check(note.Rows[1].Text.EndsWith("# check"), "Live editing syncs");
        var source = "~~~python\n# 读取文件\nfor item in range(3):\n    print(\u0022report\u0022, item)\n~~~";
        var previewPane = FindSource(ReadMarkdown(source, new Part()));
        Check(previewPane != null && previewPane.IsReadOnly && previewPane.Text.Contains("range(3)"), "Markdown code preview");
        ICSharpCode.AvalonEdit.TextEditor? FindSource(DependencyObject element)
        {
            if (element is ICSharpCode.AvalonEdit.TextEditor x) return x;
            foreach (var kid in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
            {
                var found = FindSource(kid); if (found != null) return found;
            }
            return null;
        }
        note = new Note { Title = "脚本速查", Rows = Import.Auto("1. 检查文件\n~~~bash\n# 查看最近的记录\nLOG=\u0022report.log\u0022\ntail -n 10 \u0022$LOG\u0022\n~~~\n2. 生成报表\n" + source) };
        note.Rows[0].Done = true; note.Index = 2; Shape(420, 570, Left, Top); Capture("syntax"); Shape(386, 514, Left, Top);

        note = new Note { Title = "月度报表导出", Type = "任务", Rows = Import.Parse("1. 打开销售明细表\n确认工作表中的日期与金额列。\n2. 筛选本月数据\n在日期列的筛选菜单中选择本月。\n3. 核对导出范围\n检查首尾日期和总行数。\n4. 保存为新工作簿") };
        note.Rows[0].Done = true; note.Index = 2; Build(); Capture("normal");
        var picker = ThemeMenu(title);
        picker.IsOpen = true;
        Capture("themes", picker);
        Check(picker.Items.Count == 4 && ((MenuItem)picker.Items[0]).IsChecked, "Four themes with A selected");
        picker.IsOpen = false;
        var activeEditor = editors[note.Rows[2]];
        activeEditor.CaretIndex = 3;
        foreach (var theme in Appearance.All.Skip(1).Append(Appearance.All[0]))
        {
            var item = picker.Items.OfType<MenuItem>().Single(x => (string)x.Tag == theme.Id);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            Capture("theme-" + theme.Id);
            Check(((SolidColorBrush)shell.Background).Color == (Color)ColorConverter.ConvertFromString(theme.Paper)
                && ((SolidColorBrush)progress.Foreground).Color == (Color)ColorConverter.ConvertFromString(theme.Accent)
                && titleHint.FontFamily.Source == theme.Face.Source && titleHint.FontWeight == theme.TitleWeight
                && activeEditor.FontFamily.Source == theme.Face.Source, $"Theme {theme.Id} updates colors and fonts");
            Check(activeEditor == editors[note.Rows[2]] && activeEditor.CaretIndex == 3 && note.Index == 2 && note.Count == 1,
                $"Theme {theme.Id} preserves editor, caret and progress");
            using var persisted = new Store(dir);
            Check(persisted.P.Theme == theme.Id, $"Theme {theme.Id} persists across reopen");
        }
        Check(milestones.Children.Count == 4, "One progress segment per main step");
        ((Button)milestones.Children[3]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(note.Index == 6 && note.Count == 1 && position.Text == "4 / 4", "Progress segment jumps without checking");
        ((Button)milestones.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        SwitchMode(true); Capture("paragraph"); SwitchMode(false);
        Mini(); Shape(270, 190, Left, Top); Capture("small");
        Mini();
        note = new Note
        {
            Title = "产品发布前的最后检查与回归测试清单",
            Type = "任务",
            Rows = Enumerable.Range(1, 16).Select(i => new Part($"{i}. 核对所有修改并确认验收记录已更新", "step") { Done = i % 4 == 0 }).ToList()
        };
        Shape(288, 276, Left, Top);
        Capture("narrow");
        Check(titleHint.Text == note.Title && titleHint.TextTrimming == TextTrimming.CharacterEllipsis && (string)title.ToolTip == note.Title, "Narrow title retains full text");
        Check(milestones.Children.Count == 0 && progress.Opacity == 1 && progress.Value == 4, "Continuous progress for long checklists");
        Shape(371, 658, Left, Top);
        Capture("tall");
        var popup = Popup(title);
        Item(popup, "新建步骤    Ctrl + N", NewNote);
        popup.Items.Add(new Separator());
        Item(popup, "删除本段", () => { });
        popup.IsOpen = true;
        Capture("menu", popup);
        Check(popup.ActualHeight > 45 && popup.ActualWidth > 100, "Menu template measures commands");
        popup.IsOpen = false;
        SelectTheme(Appearance.FromId("D"));
        Shape(386, 514, Left, Top);
        Library();
        Capture("dark-directory");
        Library();
        Mini(); Capture("dark-mini"); Mini();
        NewNote(); Capture("dark-blank");
        var editing = editors[note.Rows[0]];
        editing.SelectedText = "测试";
        Check(editing.CanUndo, "Typing adds an undo record");
        SelectTheme(Appearance.FromId("C"));
        editing.Undo();
        Check(editing.Text == "" && note.Blank, "Changing reading font preserves undo history");
        SelectTheme(Appearance.FromId("A"));
        Check(prefs.Theme == "A" && !library && !mini, "Reset theme on rebuilt surfaces");
        await VerifyAi(dir, Check, Capture);
        File.WriteAllLines("verify.log", log);
    }
}
