using Xunit;

namespace StepNote.Tests;

/// <summary>
/// The tray balloon is the channel that actually works for an unsigned build, so these cover it
/// directly: it must be used when no toast channel is available, and a failing toast must fall
/// back to it instead of losing the reminder.
/// </summary>
public class NotifierTests
{
    [Fact]
    public void WithoutAToastChannelTheReminderGoesToTheTray()
    {
        int balloons = 0;
        var notifier = new Notifier((_, _, _) => throw new InvalidOperationException("no channel"), _ => { },
            MakeBalloon(() => balloons++));
        Assert.False(notifier.Show("即将到期", "月度报表 · 今天 18:00", "note-1"));
        Assert.Equal(1, notifier.Balloons);
        notifier.Dispose();
    }

    [Fact]
    public void AFailingToastFallsBackToTheBalloon()
    {
        int balloons = 0;
        var notifier = new Notifier((_, _, _) => false, _ => { }, MakeBalloon(() => balloons++));
        Assert.False(notifier.Show("已到截止时间", "月度报表", "note-2"));
        Assert.Equal(1, notifier.Balloons);
        notifier.Dispose();
    }

    [Fact]
    public void ARefusingToastAlsoFallsBack()
    {
        var notifier = new Notifier((_, _, _) => throw new System.Runtime.InteropServices.COMException("released"), _ => { },
            MakeBalloon(() => { }));
        Assert.False(notifier.Show("已逾期", "报表", "note-3"));
        notifier.Dispose();
    }

    [Fact]
    public void AWorkingToastIsPreferred()
    {
        int balloons = 0;
        var notifier = new Notifier((_, _, _) => true, _ => { }, MakeBalloon(() => balloons++));
        Assert.True(notifier.Show("即将到期", "月度报表", "note-4"));
        Assert.Equal(0, notifier.Balloons);
        notifier.Dispose();
    }

    [Fact]
    public void TheNotifierSharesTheTrayIconInsteadOfMakingASecondOne()
    {
        // A Notifier owning its own visible NotifyIcon put a second StepNote icon in the tray.
        using var tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Information, Text = "test", Visible = false
        };
        var notifier = new Notifier(tray, _ => { });
        Assert.Same(tray, notifier.BalloonForTest);
        Assert.False(notifier.OwnsBalloonForTest);
        notifier.Dispose();
        // Disposing the notifier must leave the tray's icon alone; it still belongs to the tray.
        Assert.NotNull(tray.Icon);
    }

    [Fact]
    public void ClickingAReminderOpensItsNote()
    {
        string? opened = null;
        var notifier = new Notifier((_, _, _) => true, id => opened = id);
        notifier.OpenForTest("note-5");
        Assert.Equal("note-5", opened);
        notifier.Dispose();
    }

    [Fact]
    public void BalloonTextIsClampedToTheShellLimits()
    {
        // The shell truncates balloon titles at 63 and text at 255 characters.
        Assert.Equal(63, Notifier.ClipForTest(new string('a', 100), 63).Length);
        Assert.Equal(255, Notifier.ClipForTest(new string('b', 400), 255).Length);
        Assert.Equal("short", Notifier.ClipForTest("short", 63));
    }

    [Fact]
    public void PayloadIsWellFormedToastXml()
    {
        var xml = Notifier.Payload("即将到期", "月度报表 · 今天 18:00 截止 · 还剩 1 小时", "abc");
        var document = new System.Xml.XmlDocument();
        document.LoadXml(xml);
        Assert.Equal("toast", document.DocumentElement!.Name);
        Assert.Equal("abc", document.DocumentElement.GetAttribute("launch"));
        Assert.Contains("还剩 1 小时", xml);
    }

    static System.Windows.Forms.NotifyIcon MakeBalloon(Action shown)
    {
        // A real, hidden NotifyIcon keeps the balloon path honest without needing a desktop.
        var icon = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.SystemIcons.Information, Text = "test", Visible = false };
        icon.BalloonTipShown += (_, _) => shown();
        return icon;
    }
}
