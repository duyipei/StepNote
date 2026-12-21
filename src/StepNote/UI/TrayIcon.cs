using Forms = System.Windows.Forms;
namespace StepNote;

/// <summary>Notification-area icon and menu. The window supplies the actions; menu wiring stays here.</summary>
sealed class TrayIcon : IDisposable
{
    readonly Forms.ContextMenuStrip menu;
    readonly Forms.NotifyIcon icon;
    readonly Forms.ToolStripMenuItem startupItem;
    readonly Func<bool> isStartupEnabled;

    public TrayIcon(
        Action restore, Action showKeys, Func<bool> isStartupEnabled, Action<bool> setStartup,
        Action openStartupFolder, Action checkUpdates, Action exit)
    {
        this.isStartupEnabled = isStartupEnabled;
        menu = new Forms.ContextMenuStrip();
        menu.Items.Add("显示并解除穿透", null, (_, _) => restore());
        menu.Items.Add("快捷键设置", null, (_, _) => showKeys());
        startupItem = new Forms.ToolStripMenuItem("开机自动启动");
        startupItem.Click += (_, _) => setStartup(!Checked());
        menu.Items.Add(startupItem);
        menu.Items.Add("打开登录启动目录", null, (_, _) => openStartupFolder());
        menu.Items.Add("检查更新…", null, (_, _) => checkUpdates());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出 StepNote", null, (_, _) => exit());
        menu.Opening += (_, _) => RefreshStartup();
        icon = new Forms.NotifyIcon
        {
            Text = "StepNote · 步骤贴",
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.DoubleClick += (_, _) => restore();
    }

    bool Checked()
    {
        try { return isStartupEnabled(); }
        catch { return false; }
    }

    public void RefreshStartup()
    {
        try { startupItem.Checked = isStartupEnabled(); startupItem.Enabled = true; }
        catch { startupItem.Checked = false; startupItem.Enabled = false; }
    }

    public void Dispose()
    {
        icon.Dispose();
        menu.Dispose();
    }
}
