using Baken.Domain.Assessments;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Assessments;

public static class CompleteAssessment
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/current/complete", Handle);

    internal static async Task<Results<NoContent, NotFound>> Handle(
        BakenDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        if (assessment is null)
        {
            return TypedResults.NotFound();
        }

        assessment.Complete(CyFunCatalogue.Basic2025, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
