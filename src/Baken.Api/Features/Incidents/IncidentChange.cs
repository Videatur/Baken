using Baken.Domain.Incidents;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

/// <summary>
/// The steps every change to an incident shares: load it, let the aggregate
/// apply the change, save. The rules themselves are in <see cref="Incident"/>.
/// </summary>
public sealed class IncidentChange(BakenDbContext db)
{
    public async Task<Results<NoContent, NotFound>> ApplyAsync(Guid id, Action<Incident> change, CancellationToken cancellationToken)
    {
        var incident = await db.FindIncidentAsync(id, cancellationToken);
        if (incident is null)
        {
            return TypedResults.NotFound();
        }

        change(incident);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
