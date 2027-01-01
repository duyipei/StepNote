using Xunit;

namespace StepNote.Tests;

public class ReminderEngineTests
{
    static readonly DateTime Now = new(2026, 3, 4, 9, 0, 0);

    static Note Open(DateTime? due, params Part[] rows) => new()
    {
        Title = "月度报表",
        Type = "任务",
        Due = due,
        Rows = rows.Length > 0 ? rows.ToList() : new List<Part> { new Part("核对数据", "step") }
    };

    static ReminderEngine Engine(int lead = 60, DateTime? now = null, string? persisted = null) =>
        new(persisted, () => now ?? Now) { Lead = lead };

    [Fact]
    public void SilentUntilTheLeadWindowOpens()
    {
        var engine = Engine(lead: 60);
        var note = Open(Now.AddHours(3));
        Assert.Empty(engine.Collect(Now, new[] { note }, false));
        Assert.Empty(engine.Collect(Now.AddMinutes(119), new[] { note }, false));
        Assert.Single(engine.Collect(Now.AddMinutes(120), new[] { note }, false));
    }

    [Fact]
    public void OneReminderPerWindowAndNoRepeats()
    {
        var engine = Engine(lead: 60);
        var note = Open(Now.AddMinutes(30));
        Assert.Single(engine.Collect(Now, new[] { note }, false));
        for (int i = 1; i <= 12; i++) Assert.Empty(engine.Collect(Now.AddMinutes(i * 5), new[] { note }, false));
    }

    [Fact]
    public void ReminderTextNamesTheDeadline()
    {
        var engine = Engine(lead: 60);
        var reminder = engine.Collect(Now, new[] { Open(Now.AddMinutes(15)) }, false).Single();
        Assert.Equal("即将到期", reminder.Title);
        Assert.Contains("月度报表", reminder.Body);
        Assert.Contains("还剩 15 分钟", reminder.Body);
    }

    [Fact]
    public void LeadTimeShorterThanTenMinutesStillReminds()
    {
        var engine = Engine(lead: 10);
        var note = Open(Now.AddMinutes(8));
        Assert.Single(engine.Collect(Now, new[] { note }, false));
        Assert.Empty(engine.Collect(Now.AddMinutes(2), new[] { note }, false));
    }

    [Fact]
    public void ZeroLeadDisablesTheWindowButNotTheSweep()
    {
        var engine = Engine(lead: 0);
        Assert.Empty(engine.Collect(Now, new[] { Open(Now.AddMinutes(10)) }, false));
        var swept = engine.Collect(Now, new[] { Open(Now.AddHours(-2)) }, true);
        Assert.Single(swept);
        Assert.True(swept[0].Overdue);
    }

    [Fact]
    public void CompletedNotesAreQuiet()
    {
        var engine = Engine();
        var note = Open(Now.AddMinutes(20));
        note.Finished = true;
        Assert.Empty(engine.Collect(Now, new[] { note }, true));
    }

    [Fact]
    public void SkeletonDraftsAndTemplatesAreQuiet()
    {
        var engine = Engine(lead: 0);
        var blank = new Note { Due = Now.AddHours(-1) };
        Assert.Empty(engine.Collect(Now, new[] { blank }, true));
        var template = Open(Now.AddHours(-1));
        template.Type = "模板";
        Assert.Empty(engine.Collect(Now, new[] { template }, true));
    }

    [Fact]
    public void SweepReportsEachOverdueNoteOnce()
    {
        var engine = Engine();
        var note = Open(Now.AddDays(-1));
        Assert.Single(engine.Collect(Now, new[] { note }, true));
        Assert.Empty(engine.Collect(Now, new[] { note }, true));
    }

    [Fact]
    public void StepDeadlinesRemindAndRetireWhenTheStepIsChecked()
    {
        var step = new Part("上传报表", "step") { Due = Now.AddMinutes(1) };
        var engine = Engine();
        var note = Open(null, step);
        Assert.Single(engine.Collect(Now.AddMinutes(1), new[] { note }, false));
        step.DueDone = true;
        var again = new Part("上传报表", "step") { Due = Now.AddMinutes(2) };
        var other = Open(null, again);
        Assert.Single(engine.Collect(Now.AddMinutes(2), new[] { other }, false));
    }

    [Fact]
    public void RemindersAreHeldWhileTheWindowIsTrayOnly()
    {
        var engine = Engine();
        engine.NotBefore = Now.AddMinutes(2);
        var note = Open(Now.AddMinutes(10));
        Assert.Empty(engine.Collect(Now, new[] { note }, false));
        Assert.Single(engine.Collect(Now.AddMinutes(3), new[] { note }, false));
    }

    [Fact]
    public void HistorySurvivesARestartSoAnOldWindowStaysQuiet()
    {
        var note = Open(Now.AddMinutes(20));
        var first = Engine();
        var reminder = first.Collect(Now, new[] { note }, false).Single();
        var again = Engine(persisted: first.Serialize());
        Assert.Empty(again.Collect(Now.AddMinutes(1), new[] { note }, false));
        Assert.Contains(reminder.Key, again.Serialize().Split('\n'));
    }

    [Fact]
    public void SessionScopeForgetsHistory()
    {
        var engine = Engine();
        Assert.Single(engine.Collect(Now, new[] { Open(Now.AddMinutes(20)) }, false));
        engine.Reset();
        Assert.Single(engine.Collect(Now, new[] { Open(Now.AddMinutes(20)) }, false));
    }

    [Fact]
    public void MovingADeadlineMakesItEligibleAgain()
    {
        var engine = Engine();
        var note = Open(Now.AddMinutes(20));
        Assert.Single(engine.Collect(Now, new[] { note }, false));
        note.Due = Now.AddMinutes(40);
        Assert.Single(engine.Collect(Now.AddMinutes(1), new[] { note }, false));
    }

    [Fact]
    public void HistoryIsBounded()
    {
        var engine = Engine();
        var keys = Enumerable.Range(0, 1000).Select(i => "k" + i);
        var serialized = engine.Serialize(keys);
        Assert.True(serialized.Split('\n').Length <= 400);
    }
}
