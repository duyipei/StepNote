using Xunit;

namespace StepNote.Tests;

/// <summary>
/// The deadline dialog must reach any month, not just the next few days: the jump buttons cover a
/// full year, and landing on a short month keeps the date valid.
/// </summary>
public class DeadlineMonthJumpTests
{
    static readonly DateTime Today = new(2027, 1, 1);

    [Fact]
    public void TheJumpsCoverTwelveMonthsAndTheFollowingYear()
    {
        var jumps = PanelWindow.MonthJumps(Today);
        Assert.Equal(13, jumps.Count);
        Assert.Equal(new DateTime(2027, 1, 1), jumps[0]);
        Assert.Equal(new DateTime(2027, 12, 1), jumps[11]);
        Assert.Equal(new DateTime(2028, 1, 1), jumps[12]);
    }

    [Fact]
    public void TheJumpsCrossAYearBoundary()
    {
        var jumps = PanelWindow.MonthJumps(new DateTime(2027, 9, 15));
        Assert.Equal(new DateTime(2027, 9, 1), jumps[0]);
        Assert.Equal(new DateTime(2028, 8, 1), jumps[11]);
        Assert.Equal(new DateTime(2028, 9, 1), jumps[11].AddMonths(1));
        Assert.Equal(new DateTime(2028, 1, 1), jumps[12]);
    }

    [Fact]
    public void LandingOnAShortMonthKeepsToday()
    {
        var today = new DateTime(2027, 1, 31);
        // February is shorter than 31 days, so the jump lands on its last day instead of overflowing.
        Assert.Equal(new DateTime(2027, 2, 28), PanelWindow.DefaultDayForMonth(new DateTime(2027, 2, 1), today));
        Assert.Equal(new DateTime(2027, 1, 31), PanelWindow.DefaultDayForMonth(new DateTime(2027, 1, 1), today));
        Assert.Equal(new DateTime(2028, 2, 29), PanelWindow.DefaultDayForMonth(new DateTime(2028, 2, 1), today));
    }

    [Fact]
    public void AnEarlyMonthKeepsTheDayNumber()
    {
        var today = new DateTime(2027, 1, 5);
        Assert.Equal(new DateTime(2027, 7, 5), PanelWindow.DefaultDayForMonth(new DateTime(2027, 7, 1), today));
        Assert.Equal(new DateTime(2028, 1, 5), PanelWindow.DefaultDayForMonth(new DateTime(2028, 1, 1), today));
    }
}
