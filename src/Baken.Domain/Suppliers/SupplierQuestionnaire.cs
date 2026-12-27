using Baken.Domain.Common;

namespace Baken.Domain.Suppliers;

public enum QuestionnaireStatus
{
    Waiting,
    Answered,
    Expired,
    Withdrawn,
}

public enum SupplierAnswer
{
    No,
    Partially,
    Yes,
}

/// <summary>
/// A questionnaire sent to one supplier. The supplier has no account: whoever holds the secret
/// link may answer once, until it expires. Only a hash of the link's token is stored.
/// </summary>
public sealed class SupplierQuestionnaire : AggregateRoot
{
    private static readonly TimeSpan Validity = TimeSpan.FromDays(30);

    private Dictionary<string, SupplierAnswer> _answers = [];

    public Guid SupplierId { get; private init; }
    public string TokenHash { get; private init; } = string.Empty;
    public DateTimeOffset SentAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? AnsweredAt { get; private set; }
    public DateTimeOffset? WithdrawnAt { get; private set; }

    /// <summary>Name the respondent typed. It isn't verified, only shown next to the answers.</summary>
    public string? RespondentName { get; private set; }

    public string? Remarks { get; private set; }

    /// <summary>Weighted share of the questions answered favourably, from 0 to 100.</summary>
    public int? Score { get; private set; }

    /// <summary>Answers by question code.</summary>
    public IReadOnlyDictionary<string, SupplierAnswer> Answers => _answers;

    private SupplierQuestionnaire()
    {
    }

    public static SupplierQuestionnaire Send(Supplier supplier, InvitationToken token, DateTimeOffset now) => new()
    {
        TenantId = supplier.TenantId,
        SupplierId = supplier.Id,
        TokenHash = token.Hash,
        SentAt = now,
        ExpiresAt = now + Validity,
    };

    public QuestionnaireStatus StatusAt(DateTimeOffset now) => this switch
    {
        { AnsweredAt: not null } => QuestionnaireStatus.Answered,
        { WithdrawnAt: not null } => QuestionnaireStatus.Withdrawn,
        _ => now >= ExpiresAt ? QuestionnaireStatus.Expired : QuestionnaireStatus.Waiting,
    };

    public void Answer(
        IReadOnlyDictionary<string, SupplierAnswer> answers, string respondentName, string? remarks, DateTimeOffset now)
    {
        if (StatusAt(now) != QuestionnaireStatus.Waiting)
        {
            throw new DomainException("This questionnaire can't be answered any more.");
        }

        EnsureComplete(answers);
        RespondentName = Text.Require(respondentName, "Enter your name.");
        Remarks = Text.Optional(remarks);
        _answers = new Dictionary<string, SupplierAnswer>(answers);
        Score = CalculateScore(answers);
        AnsweredAt = now;
    }

    /// <summary>Makes an unanswered link useless, for example because a new one was sent.</summary>
    public void Withdraw(DateTimeOffset now)
    {
        if (StatusAt(now) == QuestionnaireStatus.Waiting)
        {
            WithdrawnAt = now;
        }
    }

    private static void EnsureComplete(IReadOnlyDictionary<string, SupplierAnswer> answers)
    {
        var expected = SecurityQuestions.All.Select(question => question.Code);
        if (!expected.ToHashSet().SetEquals(answers.Keys))
        {
            throw new DomainException("Answer every question.");
        }
    }

    private static int CalculateScore(IReadOnlyDictionary<string, SupplierAnswer> answers)
    {
        var earned = SecurityQuestions.All.Sum(question => question.Weight * Value(answers[question.Code]));
        var possible = SecurityQuestions.All.Sum(question => question.Weight);
        return (int)Math.Round(100 * earned / possible, MidpointRounding.AwayFromZero);
    }

    private static decimal Value(SupplierAnswer answer) => answer switch
    {
        SupplierAnswer.Yes => 1m,
        SupplierAnswer.Partially => 0.5m,
        _ => 0m,
    };
}
