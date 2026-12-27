using Baken.Api.Hosting;
using Baken.Api.Security;
using Baken.Domain.Suppliers;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Suppliers;

/// <summary>
/// The only endpoints that work without signing in: a supplier opens and answers its questionnaire with the secret
/// from its link. The secret travels in a header, because URLs end up in logs.
/// </summary>
public static class QuestionnaireEndpoints
{
    public const string TokenHeader = "X-Questionnaire-Token";

    public sealed record Question(string Code, string Text);

    public sealed record QuestionnaireResponse(string AskedBy, string SupplierName, DateTimeOffset ExpiresAt, IReadOnlyList<Question> Questions);

    public sealed record AnswerRequest(Dictionary<string, SupplierAnswer> Answers, string RespondentName, string? Remarks);

    public static void MapQuestionnaires(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/questionnaires/{tenantId:guid}")
            .WithTags("Supplier questionnaire")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AnonymousPolicy);

        group.MapGet("/", Open);
        group.MapPost("/", Answer);
    }

    internal static async Task<Results<Ok<QuestionnaireResponse>, NotFound>> Open(
        Guid tenantId, HttpRequest request, BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        var questionnaire = await FindOpenAsync(tenantId, request, db, user, clock, cancellationToken);
        if (questionnaire is null)
        {
            return TypedResults.NotFound();
        }

        var supplier = await db.Suppliers.FirstAsync(s => s.Id == questionnaire.SupplierId, cancellationToken);
        var organisation = await db.Organisations.FirstOrDefaultAsync(cancellationToken);
        return TypedResults.Ok(new QuestionnaireResponse(
            organisation?.Name ?? "Your customer",
            supplier.Name,
            questionnaire.ExpiresAt,
            [.. SecurityQuestions.All.Select(question => new Question(question.Code, question.Text))]));
    }

    internal static async Task<Results<NoContent, NotFound>> Answer(
        Guid tenantId,
        AnswerRequest answer,
        HttpRequest request,
        BakenDbContext db,
        CurrentUser user,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var questionnaire = await FindOpenAsync(tenantId, request, db, user, clock, cancellationToken);
        if (questionnaire is null)
        {
            return TypedResults.NotFound();
        }

        // From here on the change is made in the respondent's name, so that is what the audit trail shows.
        user.ActFor(tenantId, $"questionnaire/{questionnaire.Id}", $"{answer.RespondentName} (supplier)");
        questionnaire.Answer(answer.Answers, answer.RespondentName, answer.Remarks, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Unknown, answered, withdrawn and expired links all give the same answer,
    /// so someone trying out links learns nothing from it.
    /// </summary>
    private static async Task<SupplierQuestionnaire?> FindOpenAsync(
        Guid tenantId, HttpRequest request, BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (request.Headers[TokenHeader].FirstOrDefault() is not { Length: > 0 } token)
        {
            return null;
        }

        user.ActFor(tenantId, "questionnaire", "Supplier");
        var hash = new InvitationToken(token).Hash;
        var questionnaire = await db.Questionnaires.FirstOrDefaultAsync(q => q.TokenHash == hash, cancellationToken);
        return questionnaire?.StatusAt(clock.GetUtcNow()) == QuestionnaireStatus.Waiting ? questionnaire : null;
    }
}
