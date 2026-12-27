using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Assessments;

public static class AnswerControl
{
    /// <param name="Documentation">Maturity 1 to 5; required when the control applies.</param>
    /// <param name="Implementation">Maturity 1 to 5; required when the control applies.</param>
    /// <param name="Notes">Required when the control doesn't apply.</param>
    public sealed record Request(bool IsApplicable, int? Documentation, int? Implementation, string? Notes);

    public static void Map(RouteGroupBuilder group) => group.MapPut("/current/answers/{code}", Handle);

    /// <summary>Returns the whole assessment, because one answer changes the category score and the total too.</summary>
    internal static async Task<Results<Ok<AssessmentResponse>, NotFound>> Handle(
        string code, Request request, BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        if (assessment is null)
        {
            return TypedResults.NotFound();
        }

        Apply(request, assessment, CyFunCatalogue.Basic2025.Find(code), user.Name, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(AssessmentResponse.From(assessment, CyFunCatalogue.Basic2025));
    }

    private static void Apply(Request request, Assessment assessment, CyFunControl control, string userName, DateTimeOffset now)
    {
        if (!request.IsApplicable)
        {
            assessment.MarkNotApplicable(control, request.Notes, userName, now);
        }
        else if (request is { Documentation: { } documentation, Implementation: { } implementation })
        {
            assessment.Score(control, documentation, implementation, request.Notes, userName, now);
        }
        else
        {
            throw new DomainException("Score both documentation and implementation.");
        }
    }
}
