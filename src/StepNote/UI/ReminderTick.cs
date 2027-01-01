using System.Windows.Threading;
namespace StepNote;

partial class PanelWindow
{
    /// <summary>
    /// Reminder timing runs off one 20-second timer instead of a timer per deadline, so a sleeping
    /// machine catches up right after waking. The first sweep waits two minutes so sign-in does not
    /// interrupt the user, and an overdue daily report is sent once per day.
    /// </summary>
    void StartReminders()
    {
        if (reminders != null)
        {
            reminders.Lead = prefs.Lead;
            reminders.Scope = prefs.RemindScope;
            return;
        }
        reminders = new ReminderEngine(prefs.RemindScope == "session" ? null : string.Join('\n', prefs.Raised))
        {
            Lead = prefs.Lead,
            Scope = prefs.RemindScope,
            // A reminder is held back briefly so signing in does not interrupt, but never long
            // enough to swallow a deadline that is about to pass.
            NotBefore = DateTime.Now.AddSeconds(30)
        };
        lastSweep = DateTime.Today.AddHours(8).AddMinutes(30);
        if (DateTime.Now >= lastSweep) lastSweep = DateTime.Now.AddSeconds(30);
        reminderTimer.Tick += (_, _) => ReminderTick();
        reminderTimer.Start();
        Trace($"started lead={reminders.Lead} scope={reminders.Scope} notes={store.Notes.Count}");
        // Draw the calendar feed once at start so Windows Calendar always sees current deadlines.
        PushCalendar();
    }

    void ReminderTick()
    {
        Trace($"tick reminders={reminders != null} remind={prefs.Remind} notBefore={(reminders?.NotBefore.ToString("HH:mm:ss") ?? "-")}");
        if (reminders == null || !prefs.Remind) return;
        var now = DateTime.Now;
        bool sweep = now >= lastSweep;
        if (sweep) lastSweep = now.Date.AddHours(8).AddMinutes(30) > now ? now.Date.AddHours(8).AddMinutes(30) : now.Date.AddDays(1).AddHours(8).AddMinutes(30);
        var due = reminders.Collect(now, store.Notes.ToList(), sweep);
        Trace($"  collected={due.Count} notes={store.Notes.Count} notifier={(notifier == null ? "null" : "ok")}");
        if (due.Count == 0) { if (sweep) SaveReminderHistory(); return; }
        foreach (var reminder in due)
        {
            // The popup is the channel that is always seen, so it carries every reminder. The tray
            // balloon is only added when the panel itself is hidden, where a second cue helps; two
            // cues at once just overlap on screen.
            var noteId = reminder.NoteId;
            ReminderPopup.Show(reminder.Title, reminder.Body, SaveReminderHistory, () => OpenFromNotice(noteId));
            Trace($"  popped '{reminder.Title}'");
            if (!IsVisible) notifier?.Show(reminder.Title, reminder.Body, noteId);
            Status(reminder.Title + " · " + reminder.Body);
        }
        SaveReminderHistory();
    }

    static readonly object traceLock = new();

    /// <summary>Appends one line to %TEMP%\StepNote-reminders.log so a missing reminder can be traced.</summary>
    internal static void Trace(string message) => ReminderLog.Write(message);

    void SaveReminderHistory()
    {
        if (reminders == null || prefs.RemindScope == "session") return;
        var keys = prefs.Raised.Concat(reminders.Serialize().Split('\n', StringSplitOptions.RemoveEmptyEntries)).Distinct().TakeLast(400).ToList();
        if (keys.Count == prefs.Raised.Count && keys.SequenceEqual(prefs.Raised)) return;
        prefs.Raised = keys;
        try { store.Save(); } catch (Exception) { }
    }

    /// <summary>A reminder was clicked: bring the window back with that note loaded.</summary>
    void OpenFromNotice(string noteId)
    {
        Restore();
        var target = store.Notes.FirstOrDefault(n => n.Id == noteId);
        if (target == null) return;
        if (mini) Mini();
        if (library) Library();
        Open(target);
        note.Index = Math.Max(0, note.Rows.FindIndex(p => p.Step && !p.Done));
        if (!mini) NavigateTo(note.Index);
    }

    /// <summary>Tray tooltip names the next deadline so it is visible without opening the window.</summary>
    void RefreshTrayText()
    {
        if (tray == null) return;
        var next = store.Notes.Where(n => n.Due.HasValue && !n.Complete && n.Type != "模板").OrderBy(n => n.Due).FirstOrDefault();
        tray.SetText(next?.Due is { } due ? $"StepNote · {next.Label} {Deadlines.When(due, DateTime.Now)} {due:HH:mm}" : "StepNote · 步骤贴");
    }

    void RefreshStatus()
    {
        var late = store.Notes.Count(n => n.Overdue);
        if (late > 0 && !library) Status($"{late} 个待办已逾期");
    }

    /// <summary>The footer mentions a late or upcoming step deadline in the open note.</summary>
    void RefreshStepHint()
    {
        if (mini || library || passing || note.Blank) return;
        var hint = StepSummary(note);
        if (hint.Length > 0) Status(hint);
    }
}
