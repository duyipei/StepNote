using System.Text.RegularExpressions;
using Xunit;

namespace StepNote.Tests;

public class CalendarExportTests
{
    static readonly DateTime Now = new(2026, 3, 4, 9, 0, 0);

    static Note Item(string title, DateTime? due, string type = "任务", bool finished = false) => new()
    {
        Title = title, Type = type, Due = due, Finished = finished,
        Rows = new List<Part> { new("a", "step") { Done = true }, new("b", "step") }
    };

    [Fact]
    public void OnlyOpenNotesWithDeadlinesAreExported()
    {
        var notes = new[]
        {
            Item("有截止", Now.AddDays(1)),
            Item("没有截止", null),
            Item("已完成", Now.AddDays(1), finished: true),
            Item("模板", Now.AddDays(1), type: "模板")
        };
        var eligible = CalendarExport.Eligible(notes);
        Assert.Single(eligible);
        Assert.Equal("有截止", eligible[0].Title);
    }

    [Fact]
    public void FeedIsAValidOrderedCalendar()
    {
        var feed = CalendarExport.Feed(new[] { Item("后", Now.AddDays(2)), Item("先", Now.AddDays(1)) }, Now);
        Assert.StartsWith("BEGIN:VCALENDAR\r\n", feed);
        Assert.EndsWith("END:VCALENDAR\r\n", feed);
        Assert.Contains("VERSION:2.0", feed);
        Assert.DoesNotContain("\n\n", feed.Replace("\r\n", "\n"));
        Assert.True(feed.IndexOf("SUMMARY:截止：先", StringComparison.Ordinal) < feed.IndexOf("SUMMARY:截止：后", StringComparison.Ordinal));
        Assert.Equal(2, feed.Split("BEGIN:VEVENT").Length - 1);
        Assert.Equal(2, feed.Split("END:VEVENT").Length - 1);
        Assert.Contains("DTSTART;VALUE=DATE:" + Now.AddDays(1).ToString("yyyyMMdd"), feed);
        Assert.Contains("DTEND;VALUE=DATE:" + Now.AddDays(2).ToString("yyyyMMdd"), feed);
        Assert.Contains("BEGIN:VALARM", feed);
        Assert.Contains("进度 1/2 步", feed);
    }

    [Fact]
    public void UidIsStableSoWindowsCalendarUpdatesInsteadOfDuplicating()
    {
        var note = Item("稳定", Now.AddDays(1));
        var first = CalendarExport.Feed(new[] { note }, Now);
        var second = CalendarExport.Feed(new[] { note }, Now.AddHours(1));
        string Uid(string feed) => Regex.Match(feed, "UID:(.+)").Groups[1].Value.Trim();
        Assert.Equal(Uid(first), Uid(second));
        Assert.Contains(note.Id, Uid(first));
    }

    [Fact]
    public void TextIsEscapedAndFolded()
    {
        Assert.Equal("a\\,b\\;c\\nd", CalendarExport.Escape("a,b;c\nd"));
        Assert.Equal("back\\\\slash", CalendarExport.Escape("back\\slash"));
        var longLine = "SUMMARY:" + new string('中', 60);
        var folded = CalendarExport.Fold(longLine);
        foreach (var line in folded.Split("\r\n")) Assert.True(System.Text.Encoding.UTF8.GetByteCount(line) <= 75, line);
        // Unfolding the soft breaks must give the original text back.
        Assert.Equal(longLine, folded.Replace("\r\n ", ""));
    }

    [Fact]
    public void EmptyFeedStillClosesCleanly()
    {
        var feed = CalendarExport.Feed(Array.Empty<Note>(), Now);
        Assert.Contains("BEGIN:VCALENDAR", feed);
        Assert.DoesNotContain("BEGIN:VEVENT", feed);
        Assert.EndsWith("END:VCALENDAR\r\n", feed);
    }

    [Fact]
    public void ToastXmlEscapesUserText()
    {
        var xml = Notifier.Payload("到期 <提醒>", "A & B \"quoted\"", "note-1");
        Assert.Contains("到期 &lt;提醒&gt;", xml);
        Assert.Contains("A &amp; B &quot;quoted&quot;", xml);
        Assert.Contains("launch=\"note-1\"", xml);
        Assert.StartsWith("<toast", xml);
    }
}
