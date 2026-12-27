using Baken.Api.Security;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baken.Api.Features.Incidents;

public static class AddNote
{
    public sealed record Request(string Message);

    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/notes", Handle);

    internal static Task<Results<NoContent, NotFound>> Handle(
        Guid id, Request request, IncidentChange change, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken) =>
        change.ApplyAsync(id, incident => incident.AddNote(request.Message, user.Name, clock.GetUtcNow()), cancellationToken);
}
