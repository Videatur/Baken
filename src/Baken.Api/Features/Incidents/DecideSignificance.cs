using Baken.Domain.Common;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Incidents;

/// <summary>Records the decision whether the incident has to be notified. "Yes" starts the legal clock.</summary>
public static class DecideSignificance
{
    /// <param name="AwareAt">When the company became certain; required when the incident is significant.</param>
    public sealed record Request(bool IsSignificant, DateTimeOffset? AwareAt, string Rationale);

    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}/significance", Handle);

    internal static async Task<Results<NoContent, NotFound>> Handle(
        Guid id, Request request, BakenDbContext db, IncidentChange change, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (!request.IsSignificant)
        {
            return await change.ApplyAsync(id, incident => incident.DeclareNotSignificant(request.Rationale), cancellationToken);
        }

        var awareAt = request.AwareAt ?? throw new DomainException("Enter when you became aware that the incident is significant.");
        var isTrustServiceProvider = await IsTrustServiceProviderAsync(db, cancellationToken);
        return await change.ApplyAsync(
            id,
            incident => incident.DeclareSignificant(awareAt, request.Rationale, isTrustServiceProvider, clock.GetUtcNow()),
            cancellationToken);
    }

    /// <summary>Without a company profile the deadlines and the address for the reminders are unknown.</summary>
    private static async Task<bool> IsTrustServiceProviderAsync(BakenDbContext db, CancellationToken cancellationToken)
    {
        var organisation = await db.Organisations.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("Fill in the company profile first: it determines the deadlines and who is reminded.");

        return organisation.IsTrustServiceProvider;
    }
}
