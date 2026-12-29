using System.Windows.Interop;
namespace StepNote;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Installer cleanup: only remove the entry when it still points at this copy.
        if (args.Contains("--remove-startup"))
        {
            try
            {
                using var startup = StartupRegistration.ForCurrentUser();
                if (startup.IsEnabled) startup.SetEnabled(false);
                return 0;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException)
            {
                return 1;
            }
        }
        bool test = args.Contains("--verify");
        string dir = test ? AppPaths.VerificationDataDirectory() : AppPaths.DataDirectory;
        using var mutex = new System.Threading.Mutex(true, @"Local\StepNote." + Environment.UserName + (test ? Guid.NewGuid().ToString() : ""), out bool first);
        if (!first)
        {
            if (!args.Contains("--tray")) Native.PostMessage(new IntPtr(65535), Native.ActivateId, IntPtr.Zero, IntPtr.Zero);
            return 0;
        }
        try
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
            var app = new Application();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/StepNote;component/UI/Theme.xaml", UriKind.Relative)
            });
            using var store = new Store(dir);
            var appearance = Appearance.FromId(store.P.Theme);
            store.P.Theme = appearance.Id;
            appearance.Apply();
            var window = new PanelWindow(store, test);
            if (!test && args.Contains("--tray"))
            {
                app.MainWindow = window;
                new WindowInteropHelper(window).EnsureHandle();
                window.StartTray();
                return app.Run();
            }
            if (test)
            {
                window.Left = Math.Max(0, (SystemParameters.WorkArea.Width - window.Width) / 2);
                window.Top = Math.Max(0, (SystemParameters.WorkArea.Height - window.Height) / 2);
                window.Loaded += async (_, _) =>
                {
                    await System.Threading.Tasks.Task.Delay(500);
                    try { await window.Verify(dir); window.Close(); }
                    catch (Exception ex) { File.WriteAllText("failure.txt", ex.ToString()); app.Shutdown(3); }
                };
            }
            return app.Run(window);
        }
        catch (Exception ex)
        {
            if (test) File.WriteAllText("failure.txt", ex.ToString());
            else MessageBox.Show(ex.Message + "\n数据目录：" + dir, "StepNote", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }
}
