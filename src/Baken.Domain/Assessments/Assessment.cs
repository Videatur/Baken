using Baken.Domain.Common;

namespace Baken.Domain.Assessments;

/// <summary>
/// One round of self-assessment against CyFun. Companies repeat it, usually every year,
/// so a completed assessment is frozen and the next one starts from its answers.
/// </summary>
public sealed class Assessment : AggregateRoot
{
    private readonly List<ControlAnswer> _answers = [];

    public DateTimeOffset StartedAt { get; private init; }
    public string StartedBy { get; private init; } = string.Empty;
    public DateTimeOffset? CompletedAt { get; private set; }
    public IReadOnlyList<ControlAnswer> Answers => _answers;

    private Assessment()
    {
    }

    /// <summary>Starts a round, taking over the answers of <paramref name="previous"/> when there is one.</summary>
    public static Assessment Start(Guid tenantId, Assessment? previous, string startedBy, DateTimeOffset now)
    {
        if (previous is { CompletedAt: null })
        {
            throw new DomainException("Complete the current assessment before starting a new one.");
        }

        var assessment = new Assessment { TenantId = tenantId, StartedBy = startedBy, StartedAt = now };
        assessment.CopyAnswersFrom(previous);
        return assessment;
    }

    public void Score(CyFunControl control, int documentation, int implementation, string? notes, string answeredBy, DateTimeOffset now)
    {
        var answer = EditableAnswerFor(control);
        answer.Score(documentation, implementation, notes);
        answer.Sign(answeredBy, now);
    }

    public void MarkNotApplicable(CyFunControl control, string? justification, string answeredBy, DateTimeOffset now)
    {
        var answer = EditableAnswerFor(control);
        answer.MarkNotApplicable(justification);
        answer.Sign(answeredBy, now);
    }

    public void Complete(CyFunCatalogue catalogue, DateTimeOffset now)
    {
        EnsureInProgress();
        var missing = catalogue.Controls.Count(control => FindAnswer(control.Code) is null);
        if (missing > 0)
        {
            throw new DomainException($"{missing} controls still need an answer.");
        }

        CompletedAt = now;
    }

    public ControlAnswer? FindAnswer(string controlCode) =>
        _answers.FirstOrDefault(answer => answer.ControlCode == controlCode);

    private ControlAnswer EditableAnswerFor(CyFunControl control)
    {
        EnsureInProgress();
        return FindAnswer(control.Code) ?? AddAnswer(control.Code);
    }

    private ControlAnswer AddAnswer(string controlCode)
    {
        var answer = ControlAnswer.For(this, controlCode);
        _answers.Add(answer);
        return answer;
    }

    private void CopyAnswersFrom(Assessment? previous)
    {
        foreach (var old in previous?.Answers ?? [])
        {
            var copy = AddAnswer(old.ControlCode);
            if (old.IsApplicable)
            {
                copy.Score(old.Documentation!.Value, old.Implementation!.Value, old.Notes);
            }
            else
            {
                copy.MarkNotApplicable(old.Notes);
            }

            copy.Sign(old.AnsweredBy, old.AnsweredAt);
        }
    }

    private void EnsureInProgress()
    {
        if (CompletedAt is not null)
        {
            throw new DomainException("This assessment is completed and can't be changed any more.");
        }
    }
}
