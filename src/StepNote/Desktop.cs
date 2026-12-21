using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
namespace StepNote;
static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool test = args.Contains("--verify");
        string dir = test ? Path.Combine(Environment.CurrentDirectory, "verification-data", Guid.NewGuid().ToString("N")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StepNote");
        using var mutex = new System.Threading.Mutex(true, @"Local\StepNote." + Environment.UserName + (test ? Guid.NewGuid().ToString() : ""), out bool first);
        if (!first) { if (!args.Contains("--tray")) Native.PostMessage(new IntPtr(65535), Native.ActivateId, IntPtr.Zero, IntPtr.Zero); return 0; }
        try
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
            var app = new Application();
            using var store = new Store(dir);
            var w = new PanelWindow(store, test);
            if (!test && args.Contains("--tray"))
            {
                app.MainWindow = w;
                new WindowInteropHelper(w).EnsureHandle();
                w.StartTray();
                return app.Run();
            }
            if (test)
            {
                w.Left = Math.Max(0, (SystemParameters.WorkArea.Width - w.Width) / 2); w.Top = Math.Max(0, (SystemParameters.WorkArea.Height - w.Height) / 2); w.Loaded += async (_, _) =>
                {
                    await System.Threading.Tasks.Task.Delay(500);
                    try { await w.Verify(dir); w.Close(); }
                    catch (Exception ex) { File.WriteAllText("failure.txt", ex.ToString()); app.Shutdown(3); }
                };
            }
            return app.Run(w);
        }
        catch (Exception ex)
        {
            if (test) File.WriteAllText("failure.txt", ex.ToString());
            else MessageBox.Show(ex.Message + "\n数据目录：" + dir, "StepNote", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }
}
static class Native
{
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr w, int id, uint mod, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr w, int id);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int Get(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] public static extern int Set(IntPtr h, int i, int value);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    public static uint ActivateId = RegisterWindowMessage("StepNote.Restore.938712");
}
partial class PanelWindow : Window
{
    readonly Store store;
    Prefs prefs => store.P;
    readonly bool testing;
    IntPtr hwnd;
    bool passing, registered, showRegistered, loaded, closing, mini, edge, clean;
    Rect normal;
    Forms.NotifyIcon? tray;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(420) };
    public PanelWindow(Store s, bool test)
    {
        store = s; testing = test;
        Title = "StepNote · 步骤贴"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = true; Topmost = prefs.Pin && !test; ResizeMode = ResizeMode.CanResize;
        FontFamily = new FontFamily("Microsoft YaHei UI"); FontSize = 14; Foreground = Ink;
        UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var a = SystemParameters.WorkArea;
        Width = Math.Clamp(prefs.Width, 288, Math.Max(288, a.Width)); Height = Math.Clamp(prefs.Height, 216, Math.Max(216, a.Height));
        Left = prefs.X < 0 ? a.Right - Width - 22 : Math.Clamp(prefs.X, a.Left, Math.Max(a.Left, a.Right - Width));
        Top = Math.Clamp(prefs.Y, a.Top, Math.Max(a.Top, a.Bottom - Height));
        normal = new Rect(Left, Top, Width, Height);
        note = store.Notes.Where(n => !n.Complete && !n.Blank && n.Type != "模板").OrderByDescending(n => n.Id == prefs.Last).ThenByDescending(n => n.Changed).FirstOrDefault() ?? new();
        if (!store.Notes.Contains(note)) store.Notes.Add(note);
        timer.Tick += (_, _) => Flush();
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle; HwndSource.FromHwnd(hwnd).AddHook(Hook);
            if (!test)
            {
                var menu = new Forms.ContextMenuStrip();
                menu.Items.Add("显示并解除穿透", null, (_, _) => Restore());
                menu.Items.Add("快捷键设置", null, (_, _) => { Restore(); KeysDialog(); });
                menu.Items.Add("打开登录启动目录", null, (_, _) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.GetFolderPath(Environment.SpecialFolder.Startup)) { UseShellExecute = true }));
                menu.Items.Add("退出 StepNote", null, (_, _) => Close());
                tray = new() { Text = "StepNote · 步骤贴", Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), ContextMenuStrip = menu, Visible = true };
                tray.DoubleClick += (_, _) => Restore();
            }
        };
        Loaded += (_, _) => StartTray();
        Closed += (_, _) => { Native.UnregisterHotKey(hwnd, 1); Native.UnregisterHotKey(hwnd, 2); tray?.Dispose(); };
        Closing += (_, e) => { closing = true; if (!Flush()) { closing = false; e.Cancel = true; } };
        SizeChanged += (_, _) => Remember(); LocationChanged += (_, _) => Remember();
        CommandManager.AddPreviewCanExecuteHandler(this, (_, e) =>
        {
            if (e.Command == ApplicationCommands.Paste) { e.CanExecute = false; e.Handled = true; }
        });
        CommandManager.AddPreviewExecutedHandler(this, (_, e) =>
        {
            if (e.Command == ApplicationCommands.Paste) e.Handled = true;
        });
        DataObject.AddPastingHandler(this, (_, e) => e.CancelCommand());
        PreviewKeyDown += (_, e) =>
        {
            if (passing) return;
            if (e.Key == Key.Escape) { if (edge) DockEdge(); else if (library) Library(); else if (mini) Mini(); else Hide(); e.Handled = true; }
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.Z && undoImage && !library && !edge) { e.Handled = true; Undo(); return; }
                if (e.Key == Key.V)
                {
                    e.Handled = true;
                    if (!e.IsRepeat && !PasteInCode()) HandlePaste(Keyboard.FocusedElement as TextBox, Clipboard.GetDataObject);
                    return;
                }
                if (e.Key == Key.S) { Flush(); e.Handled = true; }
                if (e.Key == Key.M) { NewMemo(); e.Handled = true; }
                if (e.Key == Key.N) { NewNote(); e.Handled = true; }
                if (e.Key == Key.O) { Library(); e.Handled = true; }
            }
        };
    }
    public void StartTray()
    {
        if (loaded) return; loaded = true; BindKeys(); Build(); Visuals();
        if (!registered || !showRegistered) Status("热键冲突，请在「设置」改键");
    }
    void Remember()
    {
        if (!loaded || edge || changing || WindowState != WindowState.Normal) return;
        if (mini) { prefs.MiniWidth = Width; prefs.MiniHeight = Height; Dirty(false); return; }
        normal = new Rect(Left, Top, Width, Height); prefs.X = Left; prefs.Y = Top; prefs.Width = Width; prefs.Height = Height; Dirty(false);
    }
    void BindKeys()
    {
        Native.UnregisterHotKey(hwnd, 1); Native.UnregisterHotKey(hwnd, 2);
        uint mod = testing ? 0x4007u : 0x4001u;
        showRegistered = Native.RegisterHotKey(hwnd, 1, mod, testing ? 0x86u : prefs.ShowKey[0]);
        registered = Native.RegisterHotKey(hwnd, 2, mod, testing ? 0x87u : prefs.PassKey[0]);
    }
    IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool handled)
    {
        if ((uint)m == Native.ActivateId && !testing) { Dispatcher.BeginInvoke(new Action(Restore)); handled = true; }
        if (m == 0x312)
        {
            handled = true;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (w.ToInt32() == 1) { if (IsVisible && WindowState != WindowState.Minimized) { if (passing) Pass(); Flush(); Hide(); } else Restore(); }
                else if (w.ToInt32() == 2) { if (!IsVisible) Restore(); Pass(); }
            }));
        }
        return IntPtr.Zero;
    }
    void Restore()
    {
        if (passing) Pass();
        if (edge) DockEdge();
        Show(); WindowState = WindowState.Normal; Activate();
    }
    void Visuals()
    {
        if (hwnd == IntPtr.Zero) return;
        shell.Background = passing ? Brush("#2EFFFFFF") : Paper;
        paper.Background = Brushes.Transparent;
        Opacity = passing ? .68 : 1;
        if (passing) { shell.BorderBrush = Brush("#BDB7AE"); passInfo.Visibility = Visibility.Visible; }
        else { shell.BorderBrush = Brush("#D4CFC6"); passInfo.Visibility = Visibility.Collapsed; }
    }
    void Pass()
    {
        if (!registered && !passing) { Status("穿透快捷键冲突，请先改键"); return; }
        if (edge) DockEdge();
        if (library) Library();
        bool next = !passing;
        const int bits = 0x08000020;
        int style = Native.Get(hwnd, -20);
        Native.Set(hwnd, -20, next ? style | bits : style & ~bits);
        if (((Native.Get(hwnd, -20) & 32) != 0) != next) { Status("无法切换穿透"); return; }
        passing = next;
        if (passing) { Keyboard.ClearFocus(); Topmost = true; }
        else { Topmost = prefs.Pin && !testing; if (!testing) Activate(); }
        Visuals(); Status(passing ? "已穿透" : "已恢复操作");
    }
    void KeysDialog()
    {
        var dialog = new Window { Title = "StepNote · 快捷键", Owner = this, Width = 322, Height = 237, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush("#FBFAF7"), FontFamily = FontFamily };
        var p = new StackPanel { Margin = new Thickness(20) }; dialog.Content = p;
        ComboBox KeyRow(string name, string current)
        {
            var row = new DockPanel { Margin = new Thickness(0, 7, 0, 7) }; p.Children.Add(row);
            row.Children.Add(Txt(name + "    Alt +  ", 14)); var cb = new ComboBox { ItemsSource = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(x => x.ToString()).ToList(), SelectedItem = current, Width = 90 }; row.Children.Add(cb); return cb;
        }
        var sk = KeyRow("显示 / 隐藏", prefs.ShowKey); var pk = KeyRow("鼠标穿透  ", prefs.PassKey);
        p.Children.Add(Txt("拖动边框缩放 · Esc 隐藏或返回", 12));
        p.Children.Add(Btn("保存快捷键", () =>
        {
            if (sk.SelectedIndex == pk.SelectedIndex) { MessageBox.Show(dialog, "请选择不同的按键。"); return; }
            var old = (prefs.ShowKey, prefs.PassKey); prefs.ShowKey = (string)sk.SelectedItem; prefs.PassKey = (string)pk.SelectedItem; BindKeys();
            if (!registered || !showRegistered) { (prefs.ShowKey, prefs.PassKey) = old; BindKeys(); MessageBox.Show(dialog, "按键已被占用，请换一组。"); return; }
            dialog.Close(); Dirty(false); Build();
        }, true));
        dialog.ShowDialog();
    }
}




