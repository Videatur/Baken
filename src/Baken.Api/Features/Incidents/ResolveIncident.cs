using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

public static class ResolveIncident
{
    public sealed record Request(DateTimeOffset ResolvedAt, string RootCause);

    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/resolve", Handle);

    internal static Task<Results<NoContent, NotFound>> Handle(
        Guid id, Request request, IncidentChange change, TimeProvider clock, CancellationToken cancellationToken) =>
        change.ApplyAsync(id, incident => incident.Resolve(request.ResolvedAt, request.RootCause, clock.GetUtcNow()), cancellationToken);
}
