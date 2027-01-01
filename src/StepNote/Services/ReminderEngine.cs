namespace StepNote;

/// <summary>A reminder that has come due and has not been shown yet.</summary>
sealed record Reminder(string Key, string Title, string Body, string NoteId, bool Overdue);

/// <summary>
/// Decides when a deadline reminder is due. A periodic tick asks this class, so a machine that
/// slept through a moment still reminds shortly after waking. Each note reminds once when it enters
/// the reminder window set by the lead time (3 h, 1 h or 10 min) and once at its deadline; the daily
/// sweep reports notes that were already overdue when the app started. Keys are remembered so a
/// restart stays quiet, or dropped at every launch in session scope.
/// </summary>
sealed class ReminderEngine
{
    readonly Func<DateTime> clock;
    readonly HashSet<string> shown = new(StringComparer.Ordinal);

    public ReminderEngine(string? persisted = null, Func<DateTime>? clock = null)
    {
        this.clock = clock ?? (() => DateTime.Now);
        foreach (var key in Split(persisted)) shown.Add(key);
    }

    /// <summary>Minutes before the deadline for the built-in reminder. 0 disables it.</summary>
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

    string NoteKey(Note n) => $"{n.Id}|{n.Due?.Ticks ?? 0}|{Lead}";
    static string StepKey(Note n, Part p) => $"{n.Id}|{p.Due?.Ticks ?? 0}|step";
    static string SweepKey(Note n) => $"{n.Id}|sweep|{n.Due?.Ticks ?? 0}";

    /// <summary>The reminder offset a note currently sits in: the lead time, or 10 minutes, or the deadline.</summary>
    static int Stage(Note n, DateTime now, int lead)
    {
        if (n.Due is not { } due || n.Complete) return -1;
        var until = due - now;
        if (until.TotalMinutes <= 0) return until.TotalMinutes >= -5 ? 0 : -1;
        if (until.TotalMinutes > lead) return -1;
        return lead > 10 ? lead : 10;
    }

    /// <summary>Reminders to show now. Nothing repeats while a note stays in the same stage of one run.</summary>
    public List<Reminder> Collect(DateTime now, IEnumerable<Note> notes, bool sweep)
    {
        var result = new List<Reminder>();
        if (now < NotBefore) return result;
        int lead = Math.Clamp(Lead, 0, 10080);
        var open = notes.Where(n => n.Type != "模板" && !n.Blank).ToList();
        if (sweep)
        {
            foreach (var note in open)
            {
                if (note.Complete || note.Due is not { } due || due >= now) continue;
                var key = SweepKey(note);
                if (!shown.Add(key)) continue;
                result.Add(new(key, "有逾期的待办", $"{note.Label} · {Deadlines.Describe(due, now)}", note.Id, true));
            }
        }
        if (lead == 0) return result;
        foreach (var note in open.OrderBy(n => n.Due ?? DateTime.MaxValue))
        {
            var stage = Stage(note, now, lead);
            var key = NoteKey(note);
            if (stage < 0 || stage == 0 || shown.Contains(key)) continue;
            shown.Add(key);
            bool soon = (note.Due!.Value - now).TotalMinutes <= 30;
            result.Add(new(key, soon ? "即将到期" : "接近截止时间",
                $"{note.Label} · {Deadlines.Describe(note.Due!.Value, now)}", note.Id, false));
        }
        foreach (var note in open)
        {
            if (note.Complete) continue;
            foreach (var step in note.OpenSteps)
            {
                if (step.Due is not { } due || now < due || now >= due.AddMinutes(5)) continue;
                var key = StepKey(note, step);
                if (!shown.Add(key)) continue;
                result.Add(new(key, "子步骤到期", $"{note.Label} · {Deadlines.Describe(due, now)}", note.Id, false));
            }
        }
        return result;
    }
}
