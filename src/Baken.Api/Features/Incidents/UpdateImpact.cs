using Baken.Domain.Incidents;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

public static class UpdateImpact
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}/impact", Handle);

    internal static Task<Results<NoContent, NotFound>> Handle(
        Guid id, ImpactFacts impact, IncidentChange change, CancellationToken cancellationToken) =>
        change.ApplyAsync(id, incident => incident.UpdateImpact(impact), cancellationToken);
}
