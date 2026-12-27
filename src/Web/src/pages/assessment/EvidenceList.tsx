import { useQuery } from '@tanstack/react-query';
import type { ChangeEvent } from 'react';
import type { Evidence } from '../../api/types';
import { useApi, useChange } from '../../api/useApi';
import { useSession } from '../../auth/SessionContext';
import { can } from '../../auth/session';
import { ErrorMessage } from '../../components/ErrorMessage';
import { formatDay } from '../../lib/dates';

/** The files that prove a control. All controls share one request, each shows its own part. */
export function EvidenceList({ controlCode }: { controlCode: string }) {
  const api = useApi();
  const session = useSession();
  const evidence = useQuery({
    queryKey: ['evidence'],
    queryFn: () => api.get<Evidence[]>('/evidence'),
    select: (files) => files.filter((file) => file.controlCode === controlCode),
  });

  return (
    <div className="evidence">
      <ErrorMessage error={evidence.error} />
      <ul className="plain">
        {evidence.data?.map((file) => (
          <li key={file.id}>
            <EvidenceFile file={file} />
          </li>
        ))}
      </ul>
      {can.manageCompliance(session) && <UploadButton controlCode={controlCode} />}
    </div>
  );
}

function EvidenceFile({ file }: { file: Evidence }) {
  const download = useChange((api) => api.download(`/evidence/${file.id}/content`, file.fileName));
  return (
    <>
      <button className="link" onClick={() => download.mutate()}>
        {file.fileName}
      </button>{' '}
      <span className="muted">
        {file.uploadedBy}, {formatDay(file.uploadedAt)},{' '}
        <span title={`SHA-256 ${file.sha256}`}>fingerprint {file.sha256.slice(0, 8)}</span>
      </span>
      <ErrorMessage error={download.error} />
    </>
  );
}

function UploadButton({ controlCode }: { controlCode: string }) {
  const upload = useChange((api, file: File) => api.upload('/evidence', { controlCode, file }));

  function choose(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (file) upload.mutate(file);
    // Without this, choosing the same file again after an error does nothing.
    event.target.value = '';
  }

  return (
    <>
      <label className="upload">
        {upload.isPending ? 'Uploading…' : 'Add evidence'}
        <input
          type="file"
          accept=".pdf,.png,.jpg,.jpeg,.docx,.xlsx"
          onChange={choose}
          disabled={upload.isPending}
        />
      </label>
      <ErrorMessage error={upload.error} />
    </>
  );
}
