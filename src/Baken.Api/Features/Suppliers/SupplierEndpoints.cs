using Baken.Api.Security;
using Baken.Domain.Suppliers;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Suppliers;

/// <summary>The supplier register, for the company's own people. Suppliers answer through <see cref="QuestionnaireEndpoints"/>.</summary>
public static class SupplierEndpoints
{
    public sealed record RegisterRequest(string Name, string Service, string ContactEmail, Criticality Criticality);

    public sealed record QuestionnaireSummary(
        QuestionnaireStatus Status,
        DateTimeOffset SentAt,
        DateTimeOffset ExpiresAt,
        DateTimeOffset? AnsweredAt,
        string? RespondentName,
        string? Remarks,
        int? Score,
        IReadOnlyList<AnsweredQuestion> Answers);

    public sealed record AnsweredQuestion(string Question, SupplierAnswer Answer);

    public sealed record SupplierResponse(
        Guid Id, string Name, string Service, string ContactEmail, Criticality Criticality, RiskLevel Risk, QuestionnaireSummary? LatestQuestionnaire);

    /// <param name="Url">Shown once. It can't be looked up again, only replaced by a new link.</param>
    public sealed record InvitationResponse(string Url, DateTimeOffset ExpiresAt);

    public static void MapSuppliers(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/suppliers").WithTags("Suppliers");
        group.MapGet("/", List).RequireAuthorization(Policies.Read);
        group.MapPost("/", Register).RequireAuthorization(Policies.ManageCompliance);
        group.MapPost("/{id:guid}/invitations", Invite).RequireAuthorization(Policies.ManageCompliance);
    }

    internal static async Task<IReadOnlyList<SupplierResponse>> List(
        SupplierOverview overview, TimeProvider clock, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return [.. (await overview.LoadAsync(cancellationToken)).Select(supplier => ToResponse(supplier, now))];
    }

    internal static async Task<Created> Register(
        RegisterRequest request, BakenDbContext db, CurrentUser user, CancellationToken cancellationToken)
    {
        var supplier = Supplier.Register(
            user.RequireTenantId(), request.Name, request.Service, request.ContactEmail, request.Criticality);

        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Created($"/api/suppliers/{supplier.Id}");
    }

    /// <summary>Creates a new secret link and withdraws the ones that are still open.</summary>
    internal static async Task<Results<Ok<InvitationResponse>, NotFound>> Invite(
        Guid id, BakenDbContext db, QuestionnaireLinks links, TimeProvider clock, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (supplier is null)
        {
            return TypedResults.NotFound();
        }

        var now = clock.GetUtcNow();
        await WithdrawOpenQuestionnairesAsync(db, supplier, now, cancellationToken);

        var token = InvitationToken.Generate();
        var questionnaire = SupplierQuestionnaire.Send(supplier, token, now);
        db.Questionnaires.Add(questionnaire);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new InvitationResponse(links.Create(supplier.TenantId, token), questionnaire.ExpiresAt));
    }

    private static async Task WithdrawOpenQuestionnairesAsync(
        BakenDbContext db, Supplier supplier, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var unanswered = await db.Questionnaires
            .Where(questionnaire => questionnaire.SupplierId == supplier.Id && questionnaire.AnsweredAt == null)
            .ToListAsync(cancellationToken);

        unanswered.ForEach(questionnaire => questionnaire.Withdraw(now));
    }

    private static SupplierResponse ToResponse(AssessedSupplier assessed, DateTimeOffset now) => new(
        assessed.Supplier.Id,
        assessed.Supplier.Name,
        assessed.Supplier.Service,
        assessed.Supplier.ContactEmail,
        assessed.Supplier.Criticality,
        assessed.Risk,
        assessed.LatestQuestionnaire is { } questionnaire ? ToSummary(questionnaire, now) : null);

    private static QuestionnaireSummary ToSummary(SupplierQuestionnaire questionnaire, DateTimeOffset now) => new(
        questionnaire.StatusAt(now),
        questionnaire.SentAt,
        questionnaire.ExpiresAt,
        questionnaire.AnsweredAt,
        questionnaire.RespondentName,
        questionnaire.Remarks,
        questionnaire.Score,
        [.. SecurityQuestions.All
            .Where(question => questionnaire.Answers.ContainsKey(question.Code))
            .Select(question => new AnsweredQuestion(question.Text, questionnaire.Answers[question.Code]))]);
}
