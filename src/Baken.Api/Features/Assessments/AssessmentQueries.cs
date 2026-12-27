using Baken.Domain.Assessments;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Assessments;

internal static class AssessmentQueries
{
    /// <summary>The assessment in progress or, when there is none, the last completed one.</summary>
    public static Task<Assessment?> FindLatestAssessmentAsync(this BakenDbContext db, CancellationToken cancellationToken) =>
        db.Assessments
            .Include(assessment => assessment.Answers)
            .OrderByDescending(assessment => assessment.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
