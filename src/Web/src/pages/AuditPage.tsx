import { useInfiniteQuery } from '@tanstack/react-query';
import type { AuditEntry, AuditPage as Page, LedgerVerification } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { Badge } from '../components/Badge';
import { ErrorMessage } from '../components/ErrorMessage';
import { PageHeader } from '../components/PageHeader';
import { formatMoment } from '../lib/dates';
import { describeChange } from '../lib/auditChanges';

/** Everything that was ever changed, from a table that the database itself protects against changes. */
export function AuditPage() {
  const api = useApi();
  const pages = useInfiniteQuery({
    queryKey: ['audit'],
    queryFn: ({ pageParam }) => api.get<Page>(pageParam === null ? '/audit' : `/audit?before=${pageParam}`),
    initialPageParam: null as number | null,
    getNextPageParam: (page) => page.nextBefore,
  });
  const verify = useChange((client) => client.post<LedgerVerification>('/audit/verify'));
  const report = useChange((client) => client.download('/reports/audit', 'baken-audit-report.pdf'));

  return (
    <>
      <PageHeader title="Audit trail" intro="Who changed what, and when. Entries can't be edited or removed.">
        <button disabled={verify.isPending} onClick={() => verify.mutate()}>
          {verify.isPending ? 'Checking…' : 'Check integrity'}
        </button>
        <button className="primary" disabled={report.isPending} onClick={() => report.mutate()}>
          Download audit report
        </button>
      </PageHeader>
      <ErrorMessage error={verify.error ?? report.error ?? pages.error} />
      {verify.data && <VerificationResult result={verify.data} />}
      <AuditTable entries={pages.data?.pages.flatMap((page) => page.entries) ?? []} />
      {pages.hasNextPage && (
        <button disabled={pages.isFetchingNextPage} onClick={() => void pages.fetchNextPage()}>
          Show older entries
        </button>
      )}
    </>
  );
}

function VerificationResult({ result }: { result: LedgerVerification }) {
  return (
    <div className="card" role="status">
      <Badge tone={result.isIntact ? 'good' : 'bad'}>
        {result.isIntact ? 'The audit trail is intact' : 'The audit trail was tampered with'}
      </Badge>
      <p className="muted">
        SQL Server recalculated the hashes of the whole ledger. {describeDigests(result)}
      </p>
      {result.problem && <p className="error">{result.problem}</p>}
    </div>
  );
}

/** Without a digest from outside, someone who controls the database could have rewritten all hashes. */
function describeDigests({ digestsChecked, latestDigestAt }: LedgerVerification) {
  if (digestsChecked === 0 || !latestDigestAt) {
    return 'There is no digest outside the database yet to compare them with: the first one is made tonight.';
  }
  return `They match the digests kept outside the database: ${digestsChecked} checked, the latest of ${formatMoment(latestDigestAt)}.`;
}

function AuditTable({ entries }: { entries: AuditEntry[] }) {
  return (
    <div className="card table-card">
      <table>
        <thead>
          <tr>
            <th>When</th>
            <th>Who</th>
            <th>What</th>
            <th>Changes</th>
          </tr>
        </thead>
        <tbody>
          {entries.map((entry) => (
            <tr key={entry.sequence}>
              <td className="nowrap">{formatMoment(entry.occurredAt)}</td>
              <td>{entry.userName}</td>
              <td>
                {entry.entityType} {entry.action.toLowerCase()}
              </td>
              <td>
                <Changes entry={entry} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function Changes({ entry }: { entry: AuditEntry }) {
  const changes = Object.entries(entry.changes);
  return (
    <details>
      <summary>
        {changes.length} {changes.length === 1 ? 'field' : 'fields'}
      </summary>
      <ul className="plain changes">
        {changes.map(([field, change]) => (
          <li key={field}>
            <strong>{field}</strong> {describeChange(change)}
          </li>
        ))}
      </ul>
    </details>
  );
}
