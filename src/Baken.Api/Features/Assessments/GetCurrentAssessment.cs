using Baken.Domain.Assessments;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Assessments;

public static class GetCurrentAssessment
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/current", Handle);

    /// <summary>404 means no assessment was ever started.</summary>
    internal static async Task<Results<Ok<AssessmentResponse>, NotFound>> Handle(BakenDbContext db, CancellationToken cancellationToken)
    {
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        return assessment is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(AssessmentResponse.From(assessment, CyFunCatalogue.Basic2025));
    }
}
