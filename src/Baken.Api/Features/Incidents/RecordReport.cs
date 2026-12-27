using Baken.Api.Security;
using Baken.Domain.Incidents;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

/// <summary>
/// Records a report after it was sent through the CCB's portal (notif.safeonweb.be).
/// The portal is a web form without an API, so Baken can't send it itself.
/// </summary>
public static class RecordReport
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/reports", Handle);

    internal static Task<Results<NoContent, NotFound>> Handle(
        Guid id, ReportSubmission submission, IncidentChange change, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken) =>
        change.ApplyAsync(id, incident => incident.RecordReport(submission, user.Name, clock.GetUtcNow()), cancellationToken);
}
