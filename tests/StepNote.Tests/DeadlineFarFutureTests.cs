using Xunit;

namespace StepNote.Tests;

/// <summary>
/// Far-away deadlines: a month/day phrase must land in the future, never silently in a past year,
/// and full dates with a year must always work.
/// </summary>
public class DeadlineFarFutureTests
{
    static readonly DateTime Now = new(2027, 1, 1, 10, 0, 0);

    [Fact]
    public void AYearMonthDayPhraseCanBeFarAway()
    {
        Assert.Equal(new DateTime(2027, 6, 15, 14, 30, 0), Deadlines.Parse("2027-06-15 14:30", Now));
        Assert.Equal(new DateTime(2028, 3, 9, 18, 0, 0), Deadlines.Parse("2028年3月9日", Now));
    }

    [Fact]
    public void AMonthDayPhraseRollsIntoNextYearWhenItHasPassed()
    {
        // On 1 January, "12月25日" is this year; "1月5日" is still ahead this year...
        Assert.Equal(new DateTime(2027, 12, 25, 18, 0, 0), Deadlines.Parse("12月25日", Now));
        Assert.Equal(new DateTime(2027, 1, 5, 18, 0, 0), Deadlines.Parse("1月5日", Now));
    }

    [Fact]
    public void AMonthDayPhraseThatAlreadyPassedRollsForward()
    {
        // Late in the year, a month already gone must mean next year, not a past date.
        var december = new DateTime(2027, 12, 20, 10, 0, 0);
        Assert.Equal(new DateTime(2028, 3, 5, 18, 0, 0), Deadlines.Parse("3月5日", december));
    }

    [Fact]
    public void FarAwayTimesKeepTheirClockTime()
    {
        Assert.Equal(new DateTime(2027, 9, 1, 9, 15, 0), Deadlines.Parse("9月1日 9:15", Now));
    }
}
