using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Incidents;

public static class ListIncidents
{
    private const int MaximumCount = 200;

    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    /// <summary>The most recent incidents, newest first.</summary>
    internal static async Task<IReadOnlyList<IncidentSummary>> Handle(
        BakenDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var incidents = await db.Incidents
            .AsNoTracking()
            .Include(incident => incident.Reports)
            .OrderByDescending(incident => incident.DetectedAt)
            .ThenBy(incident => incident.Id)
            .Take(MaximumCount)
            .ToListAsync(cancellationToken);

        var now = clock.GetUtcNow();
        return [.. incidents.Select(incident => IncidentSummary.From(incident, now))];
    }
}
