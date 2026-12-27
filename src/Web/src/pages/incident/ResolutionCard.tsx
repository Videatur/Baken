import { type FormEvent, useState } from 'react';
import type { IncidentDetails } from '../../api/types';
import { useChange } from '../../api/useApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Field } from '../../components/Field';
import { formatMoment, fromInputValue, toInputValue } from '../../lib/dates';

/** The end of the incident: first resolved, then closed once every report was sent. */
export function ResolutionCard({ incident, editable }: { incident: IncidentDetails; editable: boolean }) {
  if (incident.resolvedAt) return <Resolution incident={incident} editable={editable} />;
  return editable ? <ResolveForm incident={incident} /> : null;
}

function Resolution({ incident, editable }: { incident: IncidentDetails; editable: boolean }) {
  const close = useChange((api) => api.post(`/incidents/${incident.summary.id}/close`));
  return (
    <section className="card">
      <h2>Resolution</h2>
      <dl>
        <dt>Resolved</dt>
        <dd>{incident.resolvedAt && formatMoment(incident.resolvedAt)}</dd>
        <dt>Root cause</dt>
        <dd className="prose">{incident.rootCause}</dd>
      </dl>
      <ErrorMessage error={close.error} />
      {editable && (
        <div className="buttons">
          <button className="primary" disabled={close.isPending} onClick={() => close.mutate()}>
            Close incident
          </button>
        </div>
      )}
    </section>
  );
}

function ResolveForm({ incident }: { incident: IncidentDetails }) {
  const [resolvedAt, setResolvedAt] = useState(() => toInputValue(new Date()));
  const [rootCause, setRootCause] = useState('');
  const resolve = useChange((api, input: { resolvedAt: string; rootCause: string }) =>
    api.post(`/incidents/${incident.summary.id}/resolve`, input),
  );

  function submit(event: FormEvent) {
    event.preventDefault();
    resolve.mutate({ resolvedAt: fromInputValue(resolvedAt), rootCause });
  }

  return (
    <form className="card form" onSubmit={submit}>
      <h2>Resolution</h2>
      <Field label="Resolved at">
        <input
          type="datetime-local"
          required
          value={resolvedAt}
          onChange={(event) => setResolvedAt(event.target.value)}
        />
      </Field>
      <Field label="Root cause">
        <textarea
          required
          rows={2}
          value={rootCause}
          onChange={(event) => setRootCause(event.target.value)}
        />
      </Field>
      <ErrorMessage error={resolve.error} />
      <div className="buttons">
        <button disabled={resolve.isPending}>Mark as resolved</button>
      </div>
    </form>
  );
}
