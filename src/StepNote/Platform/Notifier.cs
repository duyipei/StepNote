using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
namespace StepNote;

/// <summary>
/// Deadline reminders as a Windows notification-center toast. An unsigned app has no registered
/// shortcut, so the process app id is set explicitly; if Windows cannot show the toast (older
/// builds, toasts switched off, or no shell) a tray balloon takes over so a reminder is never lost.
/// </summary>
sealed class Notifier
{
    public const string AppId = "StepNote.Deadlines";

    readonly System.Windows.Forms.NotifyIcon? balloon;
    Func<string, string, string, bool> send;
    readonly Action<string> open;

    /// <summary>Test seam: supplies the delivery, so the wording and fallback can be checked headless.</summary>
    internal Notifier(Func<string, string, string, bool> send, Action<string> open, System.Windows.Forms.NotifyIcon? balloon = null)
    {
        this.send = send; this.open = open; this.balloon = balloon;
    }

    public Notifier(System.Drawing.Icon? trayIcon, Action<string> open) : this(
        (title, body, id) => true, open)
    {
        send = (title, body, id) => Send(title, body, id);
        try { Native.SetCurrentProcessExplicitAppUserModelID(AppId); } catch (Exception ex) when (ex is EntryPointNotFoundException or DllNotFoundException) { }
        if (trayIcon == null) return;
        balloon = new System.Windows.Forms.NotifyIcon { Icon = trayIcon, Text = "StepNote · 步骤贴", Visible = true };
        balloon.BalloonTipClicked += (_, _) => this.open(balloon.Tag as string ?? "");
    }

    /// <summary>Shows one reminder. True when the notification center accepted it.</summary>
    public bool Show(string title, string body, string noteId)
    {
        bool sent = false;
        try { sent = send(title, body, noteId); }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException or NotSupportedException or DllNotFoundException or UnauthorizedAccessException or FileNotFoundException) { sent = false; }
        if (sent) return true;
        if (balloon != null)
        {
            balloon.Tag = noteId;
            balloon.ShowBalloonTip(10000, title, body, System.Windows.Forms.ToolTipIcon.Info);
        }
        return false;
    }

    /// <summary>Toast XML for one reminder: two lines of text, launched back into the app.</summary>
    public static string Payload(string title, string body, string noteId) =>
        "<toast launch=\"" + Escape(noteId) + "\" duration=\"long\"><visual><binding template=\"ToastGeneric\">" +
        "<text>" + Escape(title) + "</text><text>" + Escape(body) + "</text>" +
        "<text placement=\"attribution\">StepNote · 步骤贴</text></binding></visual>" +
        "<actions><action content=\"打开待办\" arguments=\"open\" activationType=\"foreground\"/></actions></toast>";

    bool Send(string title, string body, string noteId)
    {
        var document = new XmlDocument();
        document.LoadXml(Payload(title, body, noteId));
        var notifier = ToastNotificationManager.CreateToastNotifier(AppId);
        var toast = new ToastNotification(document) { Tag = noteId.Length > 64 ? noteId[..64] : noteId };
        // Opening the reminder brings the floating window back with that note loaded.
        toast.Activated += (_, _) => this.open(toast.Tag);
        notifier.Show(toast);
        return true;
    }

    public static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>Used by the tests to check that a reminder opens the right note.</summary>
    internal void OpenForTest(string noteId) => open(noteId);

    public void Dispose() => balloon?.Dispose();
}
