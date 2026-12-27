using Baken.Domain.Common;

namespace Baken.Domain.Improvements;

public enum ActionStatus
{
    Open,
    InProgress,
    Done,
}

/// <summary>A task in the action plan: what will be done about a control that scores too low, by whom and by when.</summary>
public sealed class ImprovementAction : AggregateRoot
{
    public string ControlCode { get; private init; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Owner { get; private set; }
    public DateOnly DueOn { get; private set; }
    public ActionStatus Status { get; private set; }
    public DateOnly? DoneOn { get; private set; }

    private ImprovementAction()
    {
    }

    public static ImprovementAction Plan(Guid tenantId, string controlCode, string title, string? owner, DateOnly dueOn)
    {
        var action = new ImprovementAction { TenantId = tenantId, ControlCode = controlCode };
        action.Reschedule(title, owner, dueOn);
        return action;
    }

    public void Reschedule(string title, string? owner, DateOnly dueOn)
    {
        Title = Text.Require(title, "Describe the action.");
        Owner = Text.Optional(owner);
        DueOn = dueOn;
    }

    public void MoveTo(ActionStatus status, DateOnly today)
    {
        Status = status;
        DoneOn = status == ActionStatus.Done ? today : null;
    }

    public bool IsLate(DateOnly today) => Status != ActionStatus.Done && DueOn < today;
}
