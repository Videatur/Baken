using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Incidents;

public static class GetIncident
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}", Handle);

    internal static async Task<Results<Ok<IncidentDetailsResponse>, NotFound>> Handle(
        Guid id, BakenDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var incident = await db.CompleteIncidents().AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (incident is null)
        {
            return TypedResults.NotFound();
        }

        // Zero when the company profile is still empty; the fixed threshold applies then.
        var turnover = await db.Organisations.Select(organisation => organisation.AnnualTurnoverEur).FirstOrDefaultAsync(cancellationToken);
        return TypedResults.Ok(IncidentDetailsResponse.From(incident, turnover, clock.GetUtcNow()));
    }
}
