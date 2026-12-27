using Baken.Api.Security;
using Baken.Domain.Common;
using Baken.Domain.Incidents;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

public static class RegisterIncident
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    internal static async Task<Created<IncidentSummary>> Handle(
        IncidentDetails details,
        BakenDbContext db,
        IncidentNumbering numbering,
        CurrentUser user,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var tenantId = user.RequireTenantId();
        var reference = await numbering.NextReferenceAsync(tenantId, now.ToBelgianTime().Year, cancellationToken);

        var incident = Incident.Register(tenantId, reference, details, user.Name, now);
        db.Incidents.Add(incident);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/incidents/{incident.Id}", IncidentSummary.From(incident, now));
    }
}
