namespace StepNote;

/// <summary>A reminder that has come due and has not been shown yet.</summary>
sealed record Reminder(string Key, string Title, string Body, string NoteId, bool Overdue);

/// <summary>
/// Decides when a deadline reminder is due. A periodic tick asks this class, so a machine that
/// slept through a moment still reminds shortly after waking.
///
/// Every note that carries a deadline gets exactly two reminders: one when it enters the window set
/// by the lead time (or immediately, when the lead time is "at the deadline"), and one when the
/// deadline passes. A deadline that has already gone by and was never announced — the app was
/// closed, or the date was set in the past — is announced on the next tick rather than being
/// postponed to the daily overdue sweep. Keys are remembered so a restart stays quiet, or dropped
/// at every launch in session scope.
/// </summary>
sealed class ReminderEngine
{
    /// <summary>How long after the deadline a late reminder is still delivered (it catches up after sleep).</summary>
    static readonly TimeSpan LateWindow = TimeSpan.FromHours(12);

    readonly Func<DateTime> clock;
    readonly HashSet<string> shown = new(StringComparer.Ordinal);

    public ReminderEngine(string? persisted = null, Func<DateTime>? clock = null)
    {
        this.clock = clock ?? (() => DateTime.Now);
        foreach (var key in Split(persisted)) shown.Add(key);
    }

    /// <summary>Minutes before the deadline for the early reminder. 0 means "only at the deadline".</summary>
    public int Lead { get; set; } = 60;

    /// <summary>Reminders are held until this moment (tray-only start before the first display).</summary>
    public DateTime NotBefore { get; set; } = DateTime.MinValue;

    /// <summary>"remembered" keeps history across restarts; "session" re-arms at each launch.</summary>
    public string Scope { get; set; } = "remembered";

    public static IEnumerable<string> Split(string? persisted) =>
        (persisted ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Forgets shown reminders so they can fire again (session scope).</summary>
    public void Reset() => shown.Clear();

    public string Serialize(IEnumerable<string>? extra = null)
    {
        // Bound the history so a long-lived file cannot grow without limit.
        var keys = shown.Concat(extra ?? Enumerable.Empty<string>()).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
        return string.Join('\n', keys.Count <= 400 ? keys : keys.Skip(keys.Count - 400));
    }

    static string EarlyKey(Note n) => $"early|{n.Id}|{n.Due?.Ticks ?? 0}";
    static string LateKey(Note n) => $"late|{n.Id}|{n.Due?.Ticks ?? 0}";
    static string StepKey(Note n, Part p) => $"step|{n.Id}|{p.Due?.Ticks ?? 0}";
    static string SweepKey(Note n) => $"sweep|{n.Id}|{n.Due?.Ticks ?? 0}";

    /// <summary>Notes that can carry a reminder: real notes and memos, never templates.</summary>
    static bool Remindable(Note n) => n.Type != "模板";

    /// <summary>Reminders to show now. A reminder is never repeated for the same deadline.</summary>
    public List<Reminder> Collect(DateTime now, IEnumerable<Note> notes, bool sweep)
    {
        var result = new List<Reminder>();
        if (now < NotBefore) return result;
        int lead = Math.Clamp(Lead, 0, 10080);
        var open = notes.Where(n => Remindable(n) && !n.Complete).ToList();
        foreach (var note in open.OrderBy(n => n.Due ?? DateTime.MaxValue))
        {
            if (note.Due is not { } due) continue;
            var until = due - now;
            var name = note.Label;
            // The early reminder: once the note enters the window (immediately when lead is 0).
            if (!shown.Contains(EarlyKey(note)) && until.TotalMinutes <= lead && until.TotalMinutes > 0)
            {
                shown.Add(EarlyKey(note));
                var soon = until.TotalMinutes <= 30;
                result.Add(new(EarlyKey(note), soon ? "即将到期" : "接近截止时间",
                    $"{name} · {Deadlines.Describe(due, now)}", note.Id, false));
            }
            // The deadline itself, including one that already passed while the app was away.
            if (!shown.Contains(LateKey(note)) && until <= TimeSpan.Zero && -until <= LateWindow)
            {
                shown.Add(LateKey(note));
                result.Add(new(LateKey(note), "已到截止时间", $"{name} · {Deadlines.Describe(due, now)}", note.Id, true));
            }
            // Anything older than the late window is reported once by the daily sweep instead.
        }
        foreach (var note in open)
        {
            foreach (var step in note.OpenSteps)
            {
                // A step deadline that passed while the app was closed is still announced, so a
                // late start does not silently drop it.
                if (step.Due is not { } due || now < due || now >= due.Add(LateWindow)) continue;
                var key = StepKey(note, step);
                if (!shown.Add(key)) continue;
                result.Add(new(key, "子步骤到期",
                    $"{note.Label} · 截止 {due:HH:mm}（{Deadlines.Describe(due, now)}）", note.Id, true));
            }
        }
        if (sweep)
        {
            foreach (var note in open)
            {
                if (note.Due is not { } due || due >= now.AddMinutes(-5)) continue;
                var key = SweepKey(note);
                if (!shown.Add(key)) continue;
                result.Add(new(key, "有逾期的待办", $"{note.Label} · {Deadlines.Describe(due, now)}", note.Id, true));
            }
        }
        return result;
    }
}
