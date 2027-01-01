using System.Text;
namespace StepNote;

/// <summary>
/// Builds an iCalendar feed from open notes with deadlines. Copying a feed to the clipboard pastes
/// as real appointments in Windows Calendar / Outlook; the same text is also written to a .ics file.
/// </summary>
static class CalendarExport
{
    public const string CalendarName = "StepNote 待办";
    const string ProductId = "-//StepNote 步骤贴//Deadlines 1.0//CN";

    public static string Uid(Note n) => $"stepnote-{n.Id}@stepnote.local";

    /// <summary>Open notes that have a deadline and can still be reminded about, in deadline order.</summary>
    public static List<Note> Eligible(IEnumerable<Note> notes) => notes
        .Where(n => n.Due.HasValue && n.Type != "模板" && !n.Complete)
        .OrderBy(n => n.Due)
        .ToList();

    public static string Feed(IEnumerable<Note> notes, DateTime now, string? alarmMinutes = null)
    {
        var sb = new StringBuilder();
        var stamp = now.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
        sb.Append("BEGIN:VCALENDAR\r\n");
        sb.Append("VERSION:2.0\r\n");
        sb.Append("PRODID:").Append(ProductId).Append("\r\n");
        sb.Append("CALSCALE:GREGORIAN\r\n");
        sb.Append("METHOD:PUBLISH\r\n");
        sb.Append("X-WR-CALNAME:").Append(Escape(CalendarName)).Append("\r\n");
        sb.Append("X-WR-CALDESC:").Append(Escape("来自 StepNote 步骤贴的待办截止日期")).Append("\r\n");
        sb.Append("X-WR-TIMEZONE:").Append(TimeZoneInfo.Local.Id).Append("\r\n");
        foreach (var note in Eligible(notes))
        {
            var due = note.Due!.Value;
            sb.Append("BEGIN:VEVENT\r\n");
            sb.Append("UID:").Append(Uid(note)).Append("\r\n");
            sb.Append("DTSTAMP:").Append(stamp).Append("\r\n");
            sb.Append("DTSTART;VALUE=DATE:").Append(due.ToString("yyyyMMdd")).Append("\r\n");
            sb.Append("DTEND;VALUE=DATE:").Append(due.AddDays(1).ToString("yyyyMMdd")).Append("\r\n");
            sb.Append("SUMMARY:").Append(Escape("截止：" + note.Label)).Append("\r\n");
            var progress = note.Total > 0 ? $"进度 {note.Count}/{note.Total} 步。" : "";
            var description = $"{progress}截止 {due:yyyy-MM-dd HH:mm}（{Deadlines.Describe(due, now)}）。来源：StepNote 步骤贴。";
            sb.Append("DESCRIPTION:").Append(Escape(description)).Append("\r\n");
            sb.Append("CATEGORIES:").Append(Escape("StepNote")).Append("\r\n");
            sb.Append("TRANSP:TRANSPARENT\r\n");
            sb.Append("STATUS:CONFIRMED\r\n");
            sb.Append("X-STEPNOTE-DUE:").Append(due.ToString("yyyy-MM-dd HH:mm")).Append("\r\n");
            var lead = alarmMinutes ?? "60";
            if (int.TryParse(lead, out _)) sb.Append("BEGIN:VALARM\r\nTRIGGER:-PT").Append(Math.Abs(int.Parse(lead))).Append("M\r\nACTION:DISPLAY\r\nDESCRIPTION:")
                .Append(Escape("StepNote：" + note.Label + " 即将截止")).Append("\r\nEND:VALARM\r\n");
            sb.Append("END:VEVENT\r\n");
        }
        sb.Append("END:VCALENDAR\r\n");
        return sb.ToString();
    }

    /// <summary>RFC 5545 TEXT escaping plus CRLF line folding at 75 octets.</summary>
    public static string Escape(string value) => value
        .Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,")
        .Replace("\r\n", "\\n").Replace("\n", "\\n");

    public static string Fold(string value)
    {
        var sb = new StringBuilder();
        int octets = 0;
        bool start = true;
        foreach (var rune in value.EnumerateRunes())
        {
            int size = Encoding.UTF8.GetByteCount(rune.ToString());
            if (!start && octets + size > 73)
            {
                sb.Append("\r\n ");
                octets = 1;
            }
            sb.Append(rune.ToString());
            octets += size;
            start = false;
        }
        return sb.ToString();
    }

    public static void Save(string path, string feed)
    {
        var folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
        File.WriteAllText(path, feed, new UTF8Encoding(false));
    }
}
