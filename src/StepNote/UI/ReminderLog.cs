namespace StepNote;

/// <summary>
/// A small line-per-event log for reminder timing. Deadlines are hard to observe otherwise: the
/// only evidence used to be a popup, so a reminder that was computed but not shown looked the same
/// as one that never fired. The file stays in the temporary folder.
/// </summary>
static class ReminderLog
{
    static readonly object gate = new();

    public static string Path => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "StepNote-reminders.log");

    public static void Write(string message)
    {
        try
        {
            lock (gate)
                File.AppendAllText(Path, DateTime.Now.ToString("HH:mm:ss") + " " + message + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
