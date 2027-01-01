using Xunit;

namespace StepNote.Tests;

/// <summary>
/// A deadline months away must still be scheduled: the early reminder fires in the lead window and
/// nothing appears before that. Only nearby days used to be covered, which hid broken long dates.
/// </summary>
public class FarDeadlineReminderTests
{
    static Note WithDue(DateTime due) => new()
    {
        Id = "n1", Title = "季度报告", Type = "笔记", Due = due
    };

    [Fact]
    public void ADateMonthsAwayStaysQuietUntilItsLeadWindow()
    {
        var due = new DateTime(2027, 7, 1, 9, 0, 0);
        var engine = new ReminderEngine { Lead = 60 };
        var note = WithDue(due);

        Assert.Empty(engine.Collect(new DateTime(2027, 1, 5, 10, 0, 0), new[] { note }, false));
        Assert.Empty(engine.Collect(new DateTime(2027, 6, 1, 10, 0, 0), new[] { note }, false));
        // One hour before is inside the lead window.
        var fired = engine.Collect(new DateTime(2027, 7, 1, 8, 30, 0), new[] { note }, false);
        Assert.Single(fired);
        Assert.False(fired[0].Overdue);
    }

    [Fact]
    public void ADateMonthsAwayStillRemindsWhenItPasses()
    {
        var due = new DateTime(2027, 7, 1, 9, 0, 0);
        var engine = new ReminderEngine { Lead = 1440 };
        var note = WithDue(due);
        var fired = engine.Collect(new DateTime(2027, 7, 1, 9, 30, 0), new[] { note }, false);
        Assert.Single(fired);
        Assert.True(fired[0].Overdue);
    }

    [Fact]
    public void AWeekLongLeadCanBeSelected()
    {
        // The reminder settings offer leads up to a week so a far date gives early notice.
        var due = new DateTime(2027, 7, 1, 9, 0, 0);
        var engine = new ReminderEngine { Lead = 10080 };
        var note = WithDue(due);
        Assert.Empty(engine.Collect(new DateTime(2027, 6, 20, 9, 0, 0), new[] { note }, false));
        Assert.Single(engine.Collect(new DateTime(2027, 6, 25, 9, 0, 0), new[] { note }, false));
    }
}
