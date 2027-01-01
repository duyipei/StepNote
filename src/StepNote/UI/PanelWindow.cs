using System.Windows.Interop;
using System.Windows.Threading;
namespace StepNote;

/// <summary>Floating panel shell: window lifetime, global hotkeys, click-through and tray wiring.</summary>
partial class PanelWindow : Window
{
    readonly Store store;
    Prefs prefs => store.P;
    readonly bool testing;
    IntPtr hwnd;
    bool passing, loaded, closing, mini, edge, clean;
    Rect normal;
    TrayIcon? tray;
    HotkeyRegistration? keys;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(420) };
    ReminderEngine? reminders;
    Notifier? notifier;
    readonly DispatcherTimer reminderTimer = new() { Interval = TimeSpan.FromSeconds(20) };
    DateTime lastSweep = DateTime.MinValue;

    bool ShowKeyRegistered => keys?.ShowRegistered == true;
    bool PassKeyRegistered => keys?.PassRegistered == true;

    public PanelWindow(Store s, bool test)
    {
        store = s; testing = test;
        Title = "StepNote · 步骤贴"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = true; Topmost = prefs.Pin && !test; ResizeMode = ResizeMode.CanResize;
        FontFamily = (FontFamily)Application.Current.FindResource("InterfaceFont");
        FontSize = 14;
        Foreground = Ink;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN");
        var a = SystemParameters.WorkArea;
        Width = Math.Clamp(prefs.Width, 288, Math.Max(288, a.Width)); Height = Math.Clamp(prefs.Height, 216, Math.Max(216, a.Height));
        Left = prefs.X < 0 ? a.Right - Width - 22 : Math.Clamp(prefs.X, a.Left, Math.Max(a.Left, a.Right - Width));
        Top = Math.Clamp(prefs.Y, a.Top, Math.Max(a.Top, a.Bottom - Height));
        normal = new Rect(Left, Top, Width, Height);
        note = store.Notes.Where(n => !n.Complete && !n.Blank && n.Type != "模板").OrderByDescending(n => n.Id == prefs.Last).ThenByDescending(n => n.Changed).FirstOrDefault() ?? new();
        if (!store.Notes.Contains(note)) store.Notes.Add(note);
        if (note.Blank) fresh = note;
        IsVisibleChanged += (_, _) => { if (!IsVisible) CancelAi(); };
        timer.Tick += (_, _) => Flush();
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle; HwndSource.FromHwnd(hwnd).AddHook(Hook);
            if (!test) CreateTray();
        };
        Loaded += (_, _) => StartTray();
        Closed += (_, _) => { keys?.Unregister(); tray?.Dispose(); notifier?.Dispose(); };
        Closing += (_, e) => { CancelAi(); closing = true; if (!Flush()) { closing = false; e.Cancel = true; } };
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
        PreviewMouseLeftButtonUp += (_, e) => { if (edgeDragTimer != null) { EndEdgeDrag(); e.Handled = true; } };
        PreviewMouseMove += (_, e) => { if (edgeDragTimer != null && e.LeftButton == MouseButtonState.Released) EndEdgeDrag(); };
        PreviewKeyDown += (_, e) =>
        {
            if (passing) return;
            if (e.Key == Key.Escape) { if (Drill) LeaveDrill(); else if (edge) DockEdge(); else if (library) Library(); else if (mini) Mini(); else Hide(); e.Handled = true; }
            if (e.Key == Key.Tab && !mini && !library && !edge && !Paragraph && !IsMemo && Keyboard.FocusedElement is TextBox)
            {
                var focusPart = editors.FirstOrDefault(x => x.Value == Keyboard.FocusedElement).Key;
                if (focusPart != null && focusPart.Step)
                {
                    if (Keyboard.Modifiers == ModifierKeys.None)
                    {
                        e.Handled = true;
                        ToggleLevel(focusPart);
                    }
                    else if (Keyboard.Modifiers == ModifierKeys.Shift) { e.Handled = true; Promote(focusPart); }
                }
            }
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

    void CreateTray()
    {
        if (testing || tray != null) return;
        tray = new TrayIcon(Restore, () => { Restore(); KeysDialog(); }, StartupState, SetStartup, OpenStartupFolder, CheckForUpdates, Close, () => { Restore(); ReminderSettings(); });
        // Share the tray icon: a Notifier with its own NotifyIcon made a second StepNote icon appear.
        notifier = new Notifier(tray.BalloonIcon, OpenFromNotice);
        StartReminders();
        try
        {
            // If the exe was moved after the user enabled autostart, point the entry at the new path.
            using var startup = StartupRegistration.ForCurrentUser();
            startup.RepairStaleEntry();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException) { }
    }

    (bool Enabled, string? Other) StartupState()
    {
        using var startup = StartupRegistration.ForCurrentUser();
        return startup.IsEnabled ? (true, null) : (false, startup.OtherCopy());
    }

    void SetStartup(bool enabled)
    {
        try
        {
            using var startup = StartupRegistration.ForCurrentUser();
            startup.SetEnabled(enabled);
            tray?.RefreshStartup();
            Status(startup.IsEnabled ? "已开启开机自动启动" : "已关闭开机自动启动");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException)
        {
            tray?.RefreshStartup();
            MessageBox.Show(this, "无法修改开机自启动设置。\n" + ex.Message, "StepNote", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    static void OpenStartupFolder()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.GetFolderPath(Environment.SpecialFolder.Startup)) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show("无法打开登录启动目录。\n" + ex.Message, "StepNote", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    async void CheckForUpdates()
    {
        try
        {
            Restore();
            Status("正在检查更新…");
            var latest = await UpdateChecker.FetchLatestAsync();
            if (!IsLoaded) return;
            if (!UpdateChecker.IsNewer(AppInfo.Version, latest.Version))
            {
                MessageBox.Show(this, $"当前已是最新版本（{AppInfo.DisplayVersion}）。", "StepNote 更新", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var answer = MessageBox.Show(this, $"发现新版本 {latest.Tag}（当前 {AppInfo.DisplayVersion}）。\n是否打开下载页面？", "StepNote 更新", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (answer == MessageBoxResult.Yes) OpenUrl(latest.Url);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or System.Threading.Tasks.TaskCanceledException or System.Text.Json.JsonException or FormatException)
        {
            if (!IsLoaded) return;
            MessageBox.Show(this, "暂时无法检查更新，请稍后重试，或直接打开：\n" + AppInfo.LatestReleaseUrl, "StepNote 更新", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    static void OpenUrl(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    public void StartTray(bool showEditor = true)
    {
        if (!loaded) { loaded = true; BindKeys(); }
        if (reminders != null) RefreshTrayText();
        // At sign-in the tray and hotkeys are enough. Defer editor layout and image decoding.
        if (!showEditor || Content != null) return;
        Build(); Visuals();
        if (!ShowKeyRegistered || !PassKeyRegistered) Status("热键冲突，请在「设置」改键");
    }

    void Remember()
    {
        if (!loaded || edge || changing || WindowState != WindowState.Normal) return;
        if (mini) { prefs.MiniWidth = Width; prefs.MiniHeight = Height; Dirty(false); return; }
        normal = new Rect(Left, Top, Width, Height); prefs.X = Left; prefs.Y = Top; prefs.Width = Width; prefs.Height = Height; Dirty(false);
    }

    void BindKeys()
    {
        keys ??= new HotkeyRegistration(hwnd, testing);
        keys.Bind(prefs.ShowKey, prefs.PassKey);
    }

    IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool handled)
    {
        if ((uint)m == Native.ActivateId && !testing) { Dispatcher.BeginInvoke(new Action(Restore)); handled = true; }
        if (m == 0x312 && !IsEnabled) { handled = true; return IntPtr.Zero; }
        if (m == 0x312)
        {
            handled = true;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (w.ToInt32() == HotkeyRegistration.ShowId) { if (IsVisible && WindowState != WindowState.Minimized) { if (passing) Pass(); Flush(); Hide(); } else Restore(); }
                else if (w.ToInt32() == HotkeyRegistration.PassId) { if (!IsVisible) Restore(); Pass(); }
            }));
        }
        return IntPtr.Zero;
    }

    void Restore()
    {
        StartTray();
        if (passing) Pass();
        if (edge) DockEdge();
        Show(); WindowState = WindowState.Normal; Activate();
    }

    void Visuals()
    {
        if (hwnd == IntPtr.Zero) return;
        shell.Background = passing ? Tone("PassPaper") : Paper;
        paper.Background = Brushes.Transparent;
        Opacity = passing ? .68 : 1;
        if (passing) { shell.BorderBrush = Accent; passInfo.Visibility = Visibility.Visible; }
        else { shell.BorderBrush = Tone("Outline"); passInfo.Visibility = Visibility.Collapsed; }
    }

    void Pass()
    {
        CancelAi();
        if (!PassKeyRegistered && !passing) { Status("穿透快捷键冲突，请先改键"); return; }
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
}
