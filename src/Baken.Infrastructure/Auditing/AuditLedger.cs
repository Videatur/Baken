using Baken.Infrastructure.Persistence;
using Baken.Infrastructure.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Baken.Infrastructure.Auditing;

/// <param name="DigestsChecked">Zero means that only the internal consistency of the database could be checked.</param>
/// <param name="Problem">SQL Server's explanation when the check fails.</param>
public sealed record LedgerVerification(bool IsIntact, int DigestsChecked, DateTimeOffset? LatestDigestAt, string? Problem);

/// <summary>
/// Proves that nobody rewrote the audit trail. SQL Server keeps a hash chain over the ledger table. Once a day
/// its latest hash (the "digest") is copied to write-once storage outside the database; verifying recomputes
/// the chain and compares it with those copies, so tampering with the database files doesn't go unnoticed.
/// </summary>
public sealed class AuditLedger(BakenDbContext db, DigestStore digests, TimeProvider clock)
{
    /// <summary>Older digests are covered by newer ones, because each hash includes everything before it.</summary>
    private const int DigestsToCheck = 30;

    /// <summary>
    /// SQL Server's error numbers for "a hash doesn't match". Other errors, such as
    /// a missing permission, are a problem with the check itself and must not look like tampering.
    /// </summary>
    private static readonly HashSet<int> TamperingErrors = [37366, 37367, 37368, 37371, 37372, 37495, 37496, 37499];

    public async Task SaveDigestAsync(CancellationToken cancellationToken) =>
        await digests.SaveAsync(await GenerateDigestAsync(cancellationToken), clock.GetUtcNow(), cancellationToken);

    public async Task<LedgerVerification> VerifyAsync(CancellationToken cancellationToken)
    {
        var saved = await digests.LoadLatestAsync(DigestsToCheck, cancellationToken);

        // Before the first daily digest there is nothing outside the database to compare with.
        // The current digest still lets SQL Server check that the chain is consistent in itself.
        string[] digestsToCheck = saved.Count > 0
            ? [.. saved.Select(digest => digest.Json)]
            : [await GenerateDigestAsync(cancellationToken)];

        var problem = await FindProblemAsync(digestsToCheck, cancellationToken);
        return new LedgerVerification(problem is null, saved.Count, saved is [var latest, ..] ? latest.SavedAt : null, problem);
    }

    private async Task<string> GenerateDigestAsync(CancellationToken cancellationToken)
    {
        var digest = await db.Database
            .SqlQueryRaw<string>("EXEC sys.sp_generate_database_ledger_digest")
            .ToListAsync(cancellationToken);

        return digest.Single();
    }

    private async Task<string?> FindProblemAsync(string[] digestsToCheck, CancellationToken cancellationToken)
    {
        var json = $"[{string.Join(',', digestsToCheck)}]";
        try
        {
            await db.Database.ExecuteSqlAsync($"EXEC sys.sp_verify_database_ledger @digests = {json}", cancellationToken);
            return null;
        }
        catch (SqlException exception) when (TamperingErrors.Contains(exception.Number))
        {
            return exception.Message;
        }
    }
}
