using System.Text.Json;
using Baken.Api.Security;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Audit;

/// <summary>Read access to the audit trail. There is no endpoint that writes: entries appear when data changes.</summary>
public static class AuditEndpoints
{
    private const int PageSize = 50;

    public sealed record EntryResponse(
        long Sequence, DateTimeOffset OccurredAt, string UserName, AuditAction Action, string EntityType, string EntityId, JsonElement Changes);

    /// <param name="NextBefore">Pass this as <c>before</c> to get the next page; null on the last page.</param>
    public sealed record PageResponse(IReadOnlyList<EntryResponse> Entries, long? NextBefore);

    public static void MapAudit(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/audit").WithTags("Audit trail").RequireAuthorization(Policies.Audit);
        group.MapGet("/", List);
        group.MapPost("/verify", Verify);
    }

    /// <summary>
    /// Newest first. Pages continue from the last sequence number seen instead of
    /// skipping rows, so entries added in the meantime don't shift the pages.
    /// </summary>
    internal static async Task<PageResponse> List(
        BakenDbContext db, string? entityId, long? before, CancellationToken cancellationToken)
    {
        var entries = await db.AuditTrail.AsNoTracking()
            .Where(entry => entityId == null || entry.EntityId == entityId)
            .Where(entry => before == null || entry.Sequence < before)
            .OrderByDescending(entry => entry.Sequence)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var nextBefore = entries.Count == PageSize ? entries[^1].Sequence : (long?)null;
        return new PageResponse([.. entries.Select(ToResponse)], nextBefore);
    }

    internal static Task<LedgerVerification> Verify(AuditLedger ledger, CancellationToken cancellationToken) =>
        ledger.VerifyAsync(cancellationToken);

    private static EntryResponse ToResponse(AuditEntry entry) => new(
        entry.Sequence,
        entry.OccurredAt,
        entry.UserName,
        entry.Action,
        entry.EntityType,
        entry.EntityId,
        JsonSerializer.Deserialize<JsonElement>(entry.Changes));
}
