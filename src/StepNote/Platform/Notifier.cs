namespace StepNote;

/// <summary>
/// Deadline reminders. A tray balloon is the primary channel: it needs no app identity
/// registration, so it works for an unsigned build that runs from any folder. A notification-center
/// toast is attempted first only when the program does have a registered shortcut, because Windows
/// files an unidentified app's toast silently in the action center and shows no banner — which
/// looks exactly like no reminder at all.
/// </summary>
sealed class Notifier
{
    public const string AppId = "StepNote.Deadlines";

    /// <summary>How long the balloon stays before it fades (milliseconds).</summary>
    const int BalloonMilliseconds = 30000;

    readonly System.Windows.Forms.NotifyIcon? balloon;
    readonly bool ownsBalloon;
    readonly Func<string, string, string, bool>? toast;
    readonly Action<string> open;

    /// <summary>Test seam: supplies the toast delivery so the fallback can be checked headless.</summary>
    internal Notifier(Func<string, string, string, bool>? toast, Action<string> open, System.Windows.Forms.NotifyIcon? balloon = null)
    {
        this.toast = toast; this.open = open; this.balloon = balloon;
        ownsBalloon = balloon != null;
        if (balloon != null) balloon.BalloonTipClicked += (_, _) => this.open(balloon.Tag as string ?? "");
    }

    /// <summary>
    /// Uses the tray's existing icon for balloons. Creating a second NotifyIcon here would put a
    /// second StepNote icon in the notification area for the same running program.
    /// </summary>
    public Notifier(System.Windows.Forms.NotifyIcon sharedBalloon, Action<string> open)
        : this((Func<string, string, string, bool>?)null, open, sharedBalloon)
    {
        ownsBalloon = false;
    }

    /// <summary>True when reminders go to the notification center rather than the tray balloon.</summary>
    public bool Registered => toast != null;

    /// <summary>Shows one reminder. True when it went to the notification center.</summary>
    public bool Show(string title, string body, string noteId)
    {
        if (toast != null)
        {
            try
            {
                if (toast(title, body, noteId)) return true;
            }
            catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException
                or NotSupportedException or DllNotFoundException or UnauthorizedAccessException or FileNotFoundException)
            {
            }
        }
        ShowBalloon(title, body, noteId);
        return false;
    }

    /// <summary>Right-bottom tray balloon; clicking it opens the note.</summary>
    public void ShowBalloon(string title, string body, string noteId)
    {
        if (balloon == null) return;
        balloon.Tag = noteId;
        // A second balloon within a short window replaces the first; the tag routes the click.
        balloon.ShowBalloonTip(BalloonMilliseconds, Clip(title, 63), Clip(body, 255), System.Windows.Forms.ToolTipIcon.Info);
        Balloons++;
    }

    /// <summary>How many balloons this notifier has asked the tray to show (used by the tests).</summary>
    internal int Balloons { get; private set; }

    /// <summary>The shell truncates balloon titles at 63 and text at 255 characters.</summary>
    static string Clip(string text, int limit) => text.Length <= limit ? text : text[..(limit - 1)] + "…";

    internal static string ClipForTest(string text, int limit) => Clip(text, limit);

    /// <summary>Toast XML for one reminder: two lines of text, launched back into the app.</summary>
    public static string Payload(string title, string body, string noteId) =>
        "<toast launch=\"" + Escape(noteId) + "\" duration=\"long\"><visual><binding template=\"ToastGeneric\">" +
        "<text>" + Escape(title) + "</text><text>" + Escape(body) + "</text>" +
        "<text placement=\"attribution\">StepNote · 步骤贴</text></binding></visual>" +
        "<actions><action content=\"打开待办\" arguments=\"open\" activationType=\"foreground\"/></actions></toast>";

    bool Send(string title, string body, string noteId)
    {
        var document = new Windows.Data.Xml.Dom.XmlDocument();
        document.LoadXml(Payload(title, body, noteId));
        var notifier = Windows.UI.Notifications.ToastNotificationManager.CreateToastNotifier(AppId);
        // Releases the app id if Windows decided the app was uninstalled; then no banner appears.
        if (notifier.Setting != Windows.UI.Notifications.NotificationSetting.Enabled) return false;
        var toastNotice = new Windows.UI.Notifications.ToastNotification(document) { Tag = noteId.Length > 64 ? noteId[..64] : noteId };
        toastNotice.Activated += (_, _) => this.open(toastNotice.Tag);
        notifier.Show(toastNotice);
        return true;
    }

    public static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>Used by the tests to check that a reminder opens the right note.</summary>
    internal void OpenForTest(string noteId) => open(noteId);

    /// <summary>The balloon icon in use; equal to the tray icon when the two share one.</summary>
    internal System.Windows.Forms.NotifyIcon? BalloonForTest => balloon;

    /// <summary>False when the balloon icon belongs to the tray and must not be disposed here.</summary>
    internal bool OwnsBalloonForTest => ownsBalloon;

    public void Dispose()
    {
        if (ownsBalloon) balloon?.Dispose();
    }
}
