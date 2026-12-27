using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Assessments;

public static class StartAssessment
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    /// <summary>Starts a new round, filled in with the answers of the previous one.</summary>
    internal static async Task<Ok<AssessmentResponse>> Handle(
        BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        var previous = await db.FindLatestAssessmentAsync(cancellationToken);
        var assessment = Assessment.Start(user.RequireTenantId(), previous, user.Name, clock.GetUtcNow());

        db.Assessments.Add(assessment);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(AssessmentResponse.From(assessment, CyFunCatalogue.Basic2025));
    }
}
