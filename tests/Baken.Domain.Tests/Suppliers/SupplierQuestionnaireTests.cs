using Baken.Domain.Common;
using Baken.Domain.Suppliers;

namespace Baken.Domain.Tests.Suppliers;

public class SupplierQuestionnaireTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Score_weighs_the_answers()
    {
        var questionnaire = Sent();
        var answers = AllAnswered(SupplierAnswer.Yes);
        answers["mfa"] = SupplierAnswer.No;               // loses 3 of 19 points
        answers["certification"] = SupplierAnswer.Partially; // loses half a point

        questionnaire.Answer(answers, "Jan", null, Now);

        questionnaire.Score.ShouldBe(82);
        questionnaire.StatusAt(Now).ShouldBe(QuestionnaireStatus.Answered);
    }

    [Fact]
    public void A_link_works_only_once()
    {
        var questionnaire = Sent();
        questionnaire.Answer(AllAnswered(SupplierAnswer.Yes), "Jan", null, Now);

        Should.Throw<DomainException>(() => questionnaire.Answer(AllAnswered(SupplierAnswer.No), "Jan", null, Now));
    }

    [Fact]
    public void Expired_and_withdrawn_links_are_refused()
    {
        var expired = Sent();
        Should.Throw<DomainException>(() => expired.Answer(AllAnswered(SupplierAnswer.Yes), "Jan", null, Now.AddDays(30)));

        var withdrawn = Sent();
        withdrawn.Withdraw(Now);
        Should.Throw<DomainException>(() => withdrawn.Answer(AllAnswered(SupplierAnswer.Yes), "Jan", null, Now));
    }

    [Fact]
    public void Every_question_needs_an_answer()
    {
        var answers = AllAnswered(SupplierAnswer.Yes);
        answers.Remove("backups");

        Should.Throw<DomainException>(() => Sent().Answer(answers, "Jan", null, Now));
    }

    [Fact]
    public void Tokens_are_unique_and_only_their_hash_is_kept()
    {
        var token = InvitationToken.Generate();

        InvitationToken.Generate().ShouldNotBe(token);
        Sent(token).TokenHash.ShouldNotContain(token.Value);
        new InvitationToken(token.Value).Hash.ShouldBe(token.Hash);
    }

    [Theory]
    [InlineData(Criticality.High, null, RiskLevel.Unknown)]
    [InlineData(Criticality.High, 80, RiskLevel.Medium)]
    [InlineData(Criticality.Low, 80, RiskLevel.Low)]
    [InlineData(Criticality.High, 59, RiskLevel.High)]
    public void A_critical_supplier_needs_better_answers(Criticality criticality, int? score, RiskLevel expected) =>
        SupplierRisk.Assess(criticality, score).ShouldBe(expected);

    private static SupplierQuestionnaire Sent(InvitationToken? token = null)
    {
        var supplier = Supplier.Register(Guid.NewGuid(), "NetPartner", "Managed firewall", "info@netpartner.example", Criticality.High);
        return SupplierQuestionnaire.Send(supplier, token ?? InvitationToken.Generate(), Now);
    }

    private static Dictionary<string, SupplierAnswer> AllAnswered(SupplierAnswer answer) =>
        SecurityQuestions.All.ToDictionary(question => question.Code, _ => answer);
}
