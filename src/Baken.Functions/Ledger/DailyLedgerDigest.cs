using Microsoft.Azure.Functions.Worker;

namespace Baken.Functions.Ledger;

/// <summary>
/// Asks the API every night to copy the hash of the audit ledger to write-once
/// storage. Tampering after that moment can be proven with that copy.
/// </summary>
public sealed class DailyLedgerDigest(BakenApiClient api)
{
    [Function(nameof(DailyLedgerDigest))]
    public Task Run([TimerTrigger("0 0 2 * * *")] TimerInfo timer, CancellationToken cancellationToken) =>
        api.SaveLedgerDigestAsync(cancellationToken);
}
