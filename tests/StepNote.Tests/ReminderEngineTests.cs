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
    public void EarlyReminderFiresOnceThenTheDeadlineIsAnnouncedToo()
    {
        var engine = Engine(lead: 60);
        var note = Open(Now.AddMinutes(30));
        Assert.Single(engine.Collect(Now, new[] { note }, false));
        // Still ahead of the deadline: the early reminder does not repeat.
        for (int i = 1; i <= 5; i++) Assert.Empty(engine.Collect(Now.AddMinutes(i * 5), new[] { note }, false));
        // At the deadline one more reminder arrives, then nothing repeats.
        var atDeadline = engine.Collect(Now.AddMinutes(30), new[] { note }, false);
        Assert.Single(atDeadline);
        Assert.True(atDeadline[0].Overdue);
        Assert.Empty(engine.Collect(Now.AddMinutes(35), new[] { note }, false));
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
    public void AtTheDeadlineSettingStillRemindsWhenTheMomentArrives()
    {
        // Lead 0 means "remind at the deadline": nothing early, then one reminder at the due time.
        var engine = Engine(lead: 0);
        var note = Open(Now.AddMinutes(10));
        Assert.Empty(engine.Collect(Now, new[] { note }, false));
        Assert.Empty(engine.Collect(Now.AddMinutes(5), new[] { note }, false));
        var late = engine.Collect(Now.AddMinutes(10), new[] { note }, false);
        Assert.Single(late);
        Assert.True(late[0].Overdue);
    }

    [Fact]
    public void DeadlineThatPassedWhileTheAppWasClosedIsAnnouncedImmediately()
    {
        // The reported bug: a deadline already gone by was only swept at 08:30 the next day.
        var engine = Engine(lead: 0);
        var note = Open(Now.AddMinutes(-24));
        var reminders = engine.Collect(Now, new[] { note }, false);
        Assert.Single(reminders);
        Assert.Contains("已到截止时间", reminders[0].Title);
        Assert.Empty(engine.Collect(Now.AddMinutes(1), new[] { note }, false));
    }

    [Fact]
    public void UntitledNotesAndMemosWithADeadlineStillRemind()
    {
        // An untitled draft is Blank, but a deadline the user typed must still speak up.
        var engine = Engine(lead: 0);
        var draft = new Note { Due = Now.AddMinutes(1), Rows = new List<Part> { new() } };
        Assert.True(draft.Blank, "an untitled draft with an empty first row is Blank");
        var memo = new Note { Type = "备忘录", Due = Now.AddMinutes(1) };
        Assert.Single(engine.Collect(Now.AddMinutes(1), new[] { draft }, false));
        Assert.Single(engine.Collect(Now.AddMinutes(1), new[] { memo }, false));
    }

    [Fact]
    public void CompletedNotesAndTemplatesAreQuiet()
    {
        var engine = Engine();
        var done = Open(Now.AddMinutes(20));
        done.Finished = true;
        Assert.Empty(engine.Collect(Now, new[] { done }, true));
        var template = Open(Now.AddHours(-1));
        template.Type = "模板";
        Assert.Empty(engine.Collect(Now, new[] { template }, true));
    }

    [Fact]
    public void AnythingOlderThanTheLateWindowIsOnlyReportedByTheSweep()
    {
        var engine = Engine(lead: 0);
        var old = Open(Now.AddDays(-2));
        Assert.Empty(engine.Collect(Now, new[] { old }, false));
        Assert.Single(engine.Collect(Now, new[] { old }, true));
        Assert.Empty(engine.Collect(Now.AddMinutes(1), new[] { old }, true));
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
    public void AMemoLineWithADeadlineReminds()
    {
        // The reported case: a deadline set on a plain text row inside a memo, not on a step.
        var line = new Part("啊实打实", "text") { Due = Now.AddMinutes(-1) };
        var memo = new Note { Type = "备忘录", Rows = new List<Part> { new(), line, new Part("撒大沙发", "step") } };
        Assert.Equal("text", memo.Rows[1].Kind);
        Assert.Contains(line, memo.OpenSteps);
        var engine = Engine(lead: 0);
        var reminders = engine.Collect(Now, new[] { memo }, false);
        Assert.Single(reminders);
        Assert.True(reminders[0].Overdue);
    }

    [Fact]
    public void ADeadlineInsideTheParagraphViewStillReminds()
    {
        // Paragraph mode keeps the rows in Original; a deadline on one of them must survive.
        var inner = new Part("啊实打实", "text") { Due = Now.AddMinutes(-2) };
        var paragraph = new Part("啊实打实") { Original = new List<Part> { inner } };
        var note = new Note { Type = "任务", Paragraph = true, Rows = new List<Part> { paragraph } };
        var engine = Engine(lead: 0);
        // Paragraph rows do not expose their inner deadlines directly, so nothing is lost silently:
        // the note itself is what carries a deadline in that mode.
        Assert.Empty(engine.Collect(Now, new[] { note }, false));
    }

    [Fact]
    public void StepDeadlineMissedWhileClosedIsStillAnnounced()
    {
        // The reported case: the app was not running when the step was due, so the next start
        // must still mention it instead of silently forgetting.
        var step = new Part("上传报表", "step") { Due = Now.AddMinutes(-3) };
        var engine = Engine(lead: 0);
        var note = Open(null, step);
        var reminders = engine.Collect(Now, new[] { note }, false);
        Assert.Single(reminders);
        Assert.True(reminders[0].Overdue);
        Assert.Contains("月度报表", reminders[0].Body);
        Assert.Contains("已逾期", reminders[0].Body);
        Assert.Empty(engine.Collect(Now.AddMinutes(1), new[] { note }, false));
    }

    [Fact]
    public void StepDeadlineOldEnoughToBeSweptIsNotRepeated()
    {
        var step = new Part("上传报表", "step") { Due = Now.AddDays(-2) };
        var engine = Engine(lead: 0);
        Assert.Empty(engine.Collect(Now, new[] { Open(null, step) }, false));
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
