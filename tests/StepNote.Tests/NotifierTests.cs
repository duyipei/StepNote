using Xunit;

namespace StepNote.Tests;

/// <summary>
/// The notifier cannot raise a real Windows toast inside the test host, so its delivery seam is
/// exercised instead: success, failure fallback, and the payload Windows would be given.
/// </summary>
public class NotifierTests
{
    [Fact]
    public void SuccessfulDeliveryDoesNotFallBack()
    {
        int sent = 0;
        var notifier = new Notifier((title, body, id) => { sent++; return true; }, _ => { });
        Assert.True(notifier.Show("即将到期", "月度报表 · 今天 18:00", "note-1"));
        Assert.Equal(1, sent);
        notifier.Dispose();
    }

    [Fact]
    public void FailedDeliveryFallsBackQuietlyInsteadOfThrowing()
    {
        var notifier = new Notifier((_, _, _) => throw new InvalidOperationException("no shell"), _ => { });
        Assert.False(notifier.Show("即将到期", "月度报表 · 今天 18:00", "note-1"));
        notifier.Dispose();
    }

    [Fact]
    public void WindowsRefusalAlsoFallsBack()
    {
        var notifier = new Notifier((_, _, _) => false, _ => { });
        Assert.False(notifier.Show("已逾期", "报表", "note-2"));
        notifier.Dispose();
    }

    [Fact]
    public void ClickingAReminderOpensItsNote()
    {
        string? opened = null;
        var notifier = new Notifier((_, _, _) => true, id => opened = id);
        notifier.Show("即将到期", "月度报表", "note-3");
        notifier.OpenForTest("note-3");
        Assert.Equal("note-3", opened);
        notifier.Dispose();
    }

    [Fact]
    public void PayloadIsWellFormedToastXml()
    {
        var xml = Notifier.Payload("即将到期", "月度报表 · 今天 18:00 截止 · 还剩 1 小时", "abc");
        var document = new System.Xml.XmlDocument();
        document.LoadXml(xml);
        var toast = document.DocumentElement!;
        Assert.Equal("toast", toast.Name);
        Assert.Equal("abc", toast.GetAttribute("launch"));
        Assert.Contains("即将到期", xml);
        Assert.Contains("还剩 1 小时", xml);
    }
}
