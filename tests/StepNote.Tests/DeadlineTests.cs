using Xunit;
using static StepNote.Deadlines;

namespace StepNote.Tests;

public class DeadlineTests
{
    static readonly DateTime Now = new(2026, 3, 4, 9, 0, 0); // Wednesday morning

    [Theory]
    [InlineData("今天 18:00", 2026, 3, 4, 18, 0)]
    [InlineData("今天18:00", 2026, 3, 4, 18, 0)]
    [InlineData("明天 09:30", 2026, 3, 5, 9, 30)]
    [InlineData("明日9点", 2026, 3, 5, 9, 0)]
    [InlineData("后天 10:15", 2026, 3, 6, 10, 15)]
    [InlineData("2026-03-10 14:00", 2026, 3, 10, 14, 0)]
    [InlineData("2026/3/10", 2026, 3, 10, 18, 0)]
    [InlineData("3月10日 18:00", 2026, 3, 10, 18, 0)]
    [InlineData("3/10", 2026, 3, 10, 18, 0)]
    [InlineData("明天下午3点", 2026, 3, 5, 15, 0)]
    [InlineData("今天 18：00", 2026, 3, 4, 18, 0)]
    [InlineData("晚上8点30", 2026, 3, 4, 20, 30)]
    [InlineData("３月１０日 １８：００", 2026, 3, 10, 18, 0)]
    public void ParsesCommonPhrases(string text, int y, int m, int d, int h, int min)
    {
        Assert.Equal(new DateTime(y, m, d, h, min, 0), Parse(text, Now));
    }

    [Fact]
    public void UnreadableOrImpossibleTextIsRejectedRatherThanGuessed()
    {
        Assert.Null(Parse("明天 25:00", Now));
        Assert.Null(Parse("3月32日", Now));
        Assert.Null(Parse("下周见", Now));
        Assert.Null(Parse("   ", Now));
    }

    [Fact]
    public void WordingReadsNaturally()
    {
        Assert.Equal("今天 12:00 截止 · 还剩 3 小时", Describe(new DateTime(2026, 3, 4, 12, 0, 0), Now));
        Assert.Equal("明天 09:30 截止 · 还剩 1 天", Describe(new DateTime(2026, 3, 5, 9, 30, 0), Now));
        Assert.Equal("无截止日期", Describe(null, Now));
        Assert.StartsWith("昨天 18:00 已截止 · 已逾期", Describe(new DateTime(2026, 3, 3, 18, 0, 0), Now));
    }

    [Fact]
    public void BareTimeRollsOverToTomorrowOnceItHasPassed()
    {
        Assert.Equal(new DateTime(2026, 3, 4, 20, 0, 0), Parse("20:00", Now));
        Assert.Equal(new DateTime(2026, 3, 5, 8, 0, 0), Parse("8:00", Now));
        Assert.Equal(new DateTime(2026, 3, 4, 16, 0, 0), Parse("下午4点", Now));
    }

    [Fact]
    public void RoundingKeepsFiveMinuteSteps()
    {
        Assert.Equal(new DateTime(2026, 3, 4, 9, 25, 0), RoundToFive(new DateTime(2026, 3, 4, 9, 27, 41)));
        Assert.Equal(new DateTime(2026, 3, 4, 9, 30, 0), RoundToFive(new DateTime(2026, 3, 4, 9, 30, 59)));
    }

    [Fact]
    public void AgeStopsAtTwoUnits()
    {
        Assert.Equal("2 分钟", Age(Now, Now.AddMinutes(2)));
        Assert.Equal("3 小时", Age(Now, Now.AddHours(3)));
        Assert.Equal("1 天 4 小时", Age(Now, Now.AddDays(1).AddHours(4)));
        Assert.Equal("不到 1 分钟", Age(Now, Now));
        Assert.Equal("不到 1 分钟", Age(Now.AddHours(1), Now));
    }

    [Fact]
    public void ShortLabelFitsTheNarrowWindow()
    {
        Assert.Equal("45 分钟", Short(Now.AddMinutes(45), Now));
        Assert.Equal("2 小时", Short(Now.AddHours(2), Now));
        Assert.Equal("2 天", Short(Now.AddDays(2), Now));
        Assert.Equal("3月20日", Short(Now.AddDays(16), Now));
    }

    [Fact]
    public void LeadLabelsReadNaturally()
    {
        Assert.Equal("到期时", Lead(TimeSpan.Zero));
        Assert.Equal("10 分钟前", Lead(TimeSpan.FromMinutes(10)));
        Assert.Equal("1 小时前", Lead(TimeSpan.FromHours(1)));
        Assert.Equal("1 天前", Lead(TimeSpan.FromDays(1)));
    }
}
