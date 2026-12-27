using Baken.Contracts;
using Baken.Functions.Reminders;

namespace Baken.Functions.Tests;

public class ReminderWorkflowTests
{
    private static readonly NextReminder Reminder = TestReminder.Create();

    [Fact]
    public async Task It_sends_the_reminder_when_its_moment_has_come()
    {
        var context = new FakeWorkflowContext(new ReminderState(IsFinished: false, Reminder));

        await ReminderWorkflow.Run(context);

        context.TimerSetFor.ShouldBe(Reminder.SendAt.UtcDateTime);
        context.Sent.ShouldHaveSingleItem().Reminder.ShouldBe(Reminder);
        context.StartedOver.ShouldBeTrue();
    }

    [Fact]
    public async Task It_sends_nothing_when_the_deadlines_change_first()
    {
        var context = new FakeWorkflowContext(new ReminderState(IsFinished: false, Reminder), deadlinesChange: true);

        await ReminderWorkflow.Run(context);

        context.Sent.ShouldBeEmpty();
        context.TimerWasCancelled.ShouldBeTrue();
        context.StartedOver.ShouldBeTrue();
    }

    [Fact]
    public async Task Without_a_planned_reminder_it_waits_for_a_change()
    {
        var context = new FakeWorkflowContext(new ReminderState(IsFinished: false, Next: null), deadlinesChange: true);

        await ReminderWorkflow.Run(context);

        context.TimerSetFor.ShouldBeNull();
        context.StartedOver.ShouldBeTrue();
    }

    [Fact]
    public async Task It_ends_when_the_incident_is_closed()
    {
        var context = new FakeWorkflowContext(new ReminderState(IsFinished: true, Next: null));

        await ReminderWorkflow.Run(context);

        context.StartedOver.ShouldBeFalse();
    }
}
