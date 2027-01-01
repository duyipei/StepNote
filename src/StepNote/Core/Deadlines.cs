namespace StepNote;

/// <summary>
/// Due dates, reminder schedules and Windows calendar export. Everything here is pure so the
/// parsing, wording and reminder order can be checked without a window.
/// </summary>
static class Deadlines
{
    public const int TimeStep = 5;
    const int MaxRemindersPerNote = 4;

    // A note that starts from scratch with no deadline is not offered as "change the past".
    public static readonly TimeSpan DefaultLead = TimeSpan.FromHours(1);

    public static DateTime RoundToFive(DateTime t)
    {
        var r = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute - t.Minute % TimeStep, 0, t.Kind);
        return r;
    }

    // One reminder slot per note: a complete due time that is still open.
    public static bool Scheduled(Note n) => !n.Complete && !n.Due.HasValue;

    public static DateTime? Next(Note n, DateTime now) => n.Due is not { } due || now < due ? n.Due : null;

    public static TimeSpan Left(DateTime due, DateTime now) => due > now ? due - now : TimeSpan.Zero;

    /// <summary>"今天 18:00 截止 · 还剩 3 小时" — exact time, relative position and what is left.</summary>
    public static string Describe(DateTime? due, DateTime now)
    {
        if (due is not { } d) return "无截止日期";
        if (d < now) return $"{When(d, now)} {d:HH:mm} 已截止 · 已逾期 {Age(d, now)}";
        return $"{When(d, now)} {d:HH:mm} 截止 · 还剩 {Age(now, d)}";
    }

    /// <summary>"今天"/"明天"/"周三 1月7日" relative to the viewer's day.</summary>
    public static string When(DateTime t, DateTime now) => t.Date == now.Date ? "今天"
        : t.Date == now.Date.AddDays(1) ? "明天"
        : t.Date == now.Date.AddDays(-1) ? "昨天"
        : t.Date < now.Date ? $"{t:yyyy年M月d日}"
        : $"{new[] { "周日", "周一", "周二", "周三", "周四", "周五", "周六" }[(int)t.DayOfWeek]} {t:M月d日}";

    /// <summary>"今天 18:00 截止 · 还剩 3 小时" — the short form used where space is tight.</summary>
    public static string Brief(DateTime due, DateTime now) => due > now ? $"{When(due, now)} {due:HH:mm} · 剩 {Age(now, due)}" : $"已逾期 {Age(due, now)}";

    /// <summary>"3 小时 20 分钟" — at most two units.</summary>
    public static string Age(DateTime from, DateTime to)
    {
        var span = to > from ? to - from : TimeSpan.Zero;
        int days = span.Days, hours = span.Hours, minutes = span.Minutes;
        return days > 0 ? (hours > 0 ? $"{days} 天 {hours} 小时" : $"{days} 天")
            : hours > 0 ? (minutes > 0 ? $"{hours} 小时 {minutes} 分钟" : $"{hours} 小时")
            : minutes > 0 ? $"{minutes} 分钟" : "不到 1 分钟";
    }

    /// <summary>A compact chip label that fits the narrow floating window.</summary>
    public static string Short(DateTime due, DateTime now)
    {
        var left = due - now;
        if (left.TotalMinutes < 60) return left.TotalMinutes < 1 ? "已到点" : $"{(int)Math.Floor(left.TotalMinutes)} 分钟";
        if (due.Date <= now.Date.AddDays(1)) return $"{(int)left.TotalHours} 小时";
        if (due.Date <= now.Date.AddDays(6)) return $"{(int)left.TotalDays} 天";
        return due.ToString("M月d日");
    }

    /// <summary>Delay between opening the app and the first "due today" reminder, when it is still useful.</summary>
    public static TimeSpan? StartupDelay(DateTime due, DateTime now)
    {
        if (due.Date != now.Date) return null;
        var wait = due - now;
        return wait.TotalMinutes is > 5 and < 45 ? wait : null;
    }

    /// <summary>The next reminder time strictly after <paramref name="after"/>, or null when the schedule is spent.</summary>
    public static DateTime? NextReminder(DateTime due, DateTime after, IEnumerable<int> offsets)
    {
        return offsets.Distinct().Select(m => due.AddMinutes(-m)).Where(t => t > after).OrderBy(t => t).Select(t => (DateTime?)t).FirstOrDefault();
    }

    /// <summary>
    /// Slots for a note: 24 h → 1 h → 10 min → the deadline itself, cut to the handful that are still ahead,
    /// so a reminder never repeats for the same note in one run.
    /// </summary>
    public static List<DateTime> Reminders(DateTime due, DateTime now)
    {
        return new[] { 1440, 60, 10, 0 }.Select(m => due.AddMinutes(-m)).Where(t => t > now).Take(MaxRemindersPerNote).ToList();
    }

    /// <summary>Daily 8:30 sweep for everything already overdue when the app starts.</summary>
    public static DateTime NextSweep(DateTime now)
    {
        var sweep = now.Date.AddHours(8).AddMinutes(30);
        return sweep > now ? sweep : sweep.AddDays(1);
    }

    public static readonly TimeSpan[] Leads =
    {
        TimeSpan.Zero, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(1), TimeSpan.FromHours(3), TimeSpan.FromDays(1)
    };

    public static string Lead(TimeSpan lead) => lead switch
    {
        { TotalMinutes: < 1 } => "到期时",
        { TotalMinutes: < 60 } => $"{(int)lead.TotalMinutes} 分钟前",
        { TotalHours: < 24 } => $"{(int)lead.TotalHours} 小时前",
        _ => $"{(int)lead.TotalDays} 天前"
    };

    /// <summary>Accepts "2026-03-05 18:00", "3/5 18:00", "3月5日18:00", "今天 18:30", "明天下午3点", "18:00".</summary>
    public static DateTime? Parse(string text, DateTime now)
    {
        var s = (text ?? "").Trim();
        if (s.Length == 0) return null;
        s = Regex.Replace(s, "[０-９]", m => ((char)(m.Value[0] - '０' + '0')).ToString());
        s = s.Replace("／", "/");
        s = Regex.Replace(s, "\\s+", " ");
        // "下午3点" / "晚上8点30" are handled before the colon rewrite below can hide the marker.
        s = Regex.Replace(s, @"(下午|晚上|中午|上午|早上|凌晨)\s*(\d{1,2})(?:[点时:](\d{1,2})?)?", m =>
        {
            int hour = int.Parse(m.Groups[2].Value);
            bool afternoon = m.Groups[1].Value is "下午" or "晚上";
            if (afternoon && hour < 12) hour += 12;
            if (hour == 12 && m.Groups[1].Value == "凌晨") hour = 0;
            return $"{hour:00}:" + (m.Groups[3].Success ? m.Groups[3].Value.PadLeft(2, '0') : "00");
        });
        s = Regex.Replace(s, "(?<=\\d)[点时](?=\\d)", ":");
        s = Regex.Replace(s, "(?<=\\d)[点时]$", ":00");
        s = Regex.Replace(s, "(?<=\\d)[点时]分", ":");
        s = Regex.Replace(s, "(?<=\\d)[点时]", ":");
        s = s.Replace("：", ":");
        var lower = s.Replace(" ", "");

        Match time;
        DateTime date;
        try
        {
            if ((time = Regex.Match(lower, @"^(今天|今日|明天|明日|后天|大后天)(\d{1,2}(?::\d{1,2})?)?$")).Success)
            {
                date = now.Date.AddDays(time.Groups[1].Value switch { "明天" or "明日" => 1, "后天" => 2, "大后天" => 3, _ => 0 });
                var t = time.Groups[2].Value;
                return t.Length == 0 ? date.Add(DefaultTimeOfDay) : At(date, t);
            }
            if ((time = Regex.Match(lower, @"^(\d{4})[-/.年](\d{1,2})[-/.月](\d{1,2})日?([\d:]{0,5})$")).Success)
            {
                date = new DateTime(int.Parse(time.Groups[1].Value), int.Parse(time.Groups[2].Value), int.Parse(time.Groups[3].Value));
                return time.Groups[4].Value.Length == 0 ? date.Add(DefaultTimeOfDay) : At(date, time.Groups[4].Value);
            }
            if ((time = Regex.Match(lower, @"^(\d{1,2})[/月](\d{1,2})日?([\d:]{0,5})$")).Success)
            {
                // A month/day without a year means the next time that date comes round: typing
                // "3月5日" in December must not produce a date eleven months in the past.
                date = new DateTime(now.Year, int.Parse(time.Groups[1].Value), int.Parse(time.Groups[2].Value));
                var when = time.Groups[3].Value.Length == 0 ? date.Add(DefaultTimeOfDay) : At(date, time.Groups[3].Value);
                if (when < now.Date)
                {
                    var nextYear = new DateTime(now.Year + 1, date.Month, date.Day);
                    when = time.Groups[3].Value.Length == 0
                        ? nextYear.Add(DefaultTimeOfDay)
                        : At(nextYear, time.Groups[3].Value);
                }
                return when;
            }
            if ((time = Regex.Match(lower, @"^(\d{1,2})(?::(\d{1,2}))?$")).Success)
            {
                // A bare time: today when it is still ahead, otherwise the next day.
                var at = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0).AddHours(int.Parse(time.Groups[1].Value))
                    .AddMinutes(time.Groups[2].Success ? int.Parse(time.Groups[2].Value) : 0);
                return at < now.AddMinutes(-1) ? at.AddDays(1) : at;
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
        return null;
    }

    static readonly TimeSpan DefaultTimeOfDay = TimeSpan.FromHours(18);

    static DateTime At(DateTime day, string hhmm)
    {
        int hour = 18, minute = 0;
        if (hhmm.Length > 0)
        {
            var bits = hhmm.Split(':');
            hour = int.Parse(bits[0]);
            if (bits.Length > 1) minute = int.Parse(bits[1]);
        }
        // Impossible clock times ("25:00", "18:75") are rejected rather than silently clamped.
        if (hour > 23 || minute > 59) throw new ArgumentOutOfRangeException(nameof(hhmm));
        return new DateTime(day.Year, day.Month, day.Day, hour, minute, 0);
    }
}
