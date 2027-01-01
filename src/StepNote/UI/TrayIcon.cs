using Forms = System.Windows.Forms;
namespace StepNote;

/// <summary>Notification-area icon and menu. The window supplies the actions; menu wiring stays here.</summary>
sealed class TrayIcon : IDisposable
{
    readonly Forms.ContextMenuStrip menu;
    readonly Forms.NotifyIcon icon;
    readonly Forms.ToolStripMenuItem startupItem;
    readonly Func<(bool Enabled, string? Other)> startupState;

    public TrayIcon(
        Action restore, Action showKeys, Func<(bool Enabled, string? Other)> startupState, Action<bool> setStartup,
        Action openStartupFolder, Action checkUpdates, Action exit, Action? reminderSettings = null)
    {
        this.startupState = startupState;
        menu = new Forms.ContextMenuStrip();
        menu.Items.Add("显示并解除穿透", null, (_, _) => restore());
        menu.Items.Add("快捷键设置", null, (_, _) => showKeys());
        if (reminderSettings != null) menu.Items.Add("提醒与日历…", null, (_, _) => reminderSettings());
        startupItem = new Forms.ToolStripMenuItem("开机自动启动");
        startupItem.Click += (_, _) => setStartup(!startupItem.Checked);
        menu.Items.Add(startupItem);
        menu.Items.Add("Windows 启动应用设置…", null, (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                MessageBox.Show("请从 Windows 设置 → 应用 → 启动，检查 StepNote 是否已启用。", "StepNote");
            }
        });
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

    public void RefreshStartup()
    {
        try
        {
            var (enabled, other) = startupState();
            startupItem.Text = other == null ? "开机自动启动" : "开机自动启动（由其他副本管理）";
            startupItem.Checked = enabled || other != null;
            startupItem.Enabled = other == null;
            startupItem.ToolTipText = other ?? "登录后在托盘运行，实际启动受 Windows 启动应用设置控制";
        }
        catch
        {
            startupItem.Text = "开机自动启动（无法读取）";
            startupItem.Checked = false;
            startupItem.Enabled = false;
        }
    }

    /// <summary>The one notification-area icon, shared with the reminder balloon so only one shows.</summary>
    internal Forms.NotifyIcon BalloonIcon => icon;

    /// <summary>Updates the tooltip; the shell accepts at most 127 characters.</summary>
    public void SetText(string text)
    {
        try { icon.Text = text.Length > 127 ? text[..127] : text; } catch (ArgumentException) { }
    }

    public void Dispose()
    {
        icon.Dispose();
        menu.Dispose();
    }
}
