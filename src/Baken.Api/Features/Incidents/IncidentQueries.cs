using Baken.Domain.Incidents;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Incidents;

/// <summary>Loading incidents the way the aggregate needs them.</summary>
internal static class IncidentQueries
{
    /// <summary>
    /// Always with its reports, notes and reminders: the aggregate decides on the basis
    /// of its reports and would draw the wrong conclusions if they were missing.
    /// </summary>
    public static IQueryable<Incident> CompleteIncidents(this BakenDbContext db) =>
        db.Incidents
            .Include(incident => incident.Reports)
            .Include(incident => incident.Notes)
            .Include(incident => incident.Reminders);

    public static Task<Incident?> FindIncidentAsync(this BakenDbContext db, Guid id, CancellationToken cancellationToken) =>
        db.CompleteIncidents().FirstOrDefaultAsync(incident => incident.Id == id, cancellationToken);
}
