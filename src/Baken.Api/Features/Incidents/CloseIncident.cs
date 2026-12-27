using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

public static class CloseIncident
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/close", Handle);

    internal static Task<Results<NoContent, NotFound>> Handle(
        Guid id, IncidentChange change, TimeProvider clock, CancellationToken cancellationToken) =>
        change.ApplyAsync(id, incident => incident.Close(clock.GetUtcNow()), cancellationToken);
}
