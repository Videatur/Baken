import { useQuery } from '@tanstack/react-query';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import type { IncidentSummary, NewIncident } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { Countdown } from '../components/Countdown';
import { ErrorMessage } from '../components/ErrorMessage';
import { Field, Select } from '../components/Field';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { formatMoment, fromInputValue, toInputValue } from '../lib/dates';
import { categoryLabels, significanceLabels, stageLabels } from '../lib/labels';

export function IncidentsPage() {
  const api = useApi();
  const session = useSession();
  const [adding, setAdding] = useState(false);
  const incidents = useQuery({
    queryKey: ['incidents'],
    queryFn: () => api.get<IncidentSummary[]>('/incidents'),
  });

  return (
    <>
      <PageHeader title="Incidents" intro="Every security incident, also the ones that turn out to be small.">
        {can.handleIncidents(session) && !adding && (
          <button className="primary" onClick={() => setAdding(true)}>
            Register incident
          </button>
        )}
      </PageHeader>
      {adding && <NewIncidentForm onCancel={() => setAdding(false)} />}
      <Loaded query={incidents}>{(list) => <IncidentTable incidents={list} />}</Loaded>
    </>
  );
}

function IncidentTable({ incidents }: { incidents: IncidentSummary[] }) {
  if (incidents.length === 0) return <p className="muted">No incidents registered yet.</p>;
  return (
    <div className="card table-card">
      <table>
        <thead>
          <tr>
            <th>Reference</th>
            <th>Incident</th>
            <th>Detected</th>
            <th>Significance</th>
            <th>Status</th>
            <th>Next deadline</th>
          </tr>
        </thead>
        <tbody>
          {incidents.map((incident) => (
            <tr key={incident.id}>
              <td>
                <Link to={`/incidents/${incident.id}`}>{incident.reference}</Link>
              </td>
              <td>
                {incident.title}
                <div className="muted">{categoryLabels[incident.category]}</div>
              </td>
              <td>{formatMoment(incident.detectedAt)}</td>
              <td>{significanceLabels[incident.significance]}</td>
              <td>{incident.status}</td>
              <td>
                <NextDeadline incident={incident} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function NextDeadline({ incident: { nextDeadline } }: { incident: IncidentSummary }) {
  if (!nextDeadline?.dueAt) return <span className="muted">None</span>;
  return (
    <>
      {stageLabels[nextDeadline.stage]}
      <div>
        <Countdown dueAt={nextDeadline.dueAt} />
      </div>
    </>
  );
}

function NewIncidentForm({ onCancel }: { onCancel: () => void }) {
  const navigate = useNavigate();
  const [incident, setIncident] = useState<NewIncident>(() => ({
    title: '',
    description: '',
    category: 'Phishing',
    affectedServices: '',
    detectedAt: toInputValue(new Date()),
  }));
  const register = useChange((api, input: NewIncident) => api.post<{ id: string }>('/incidents', input));

  const change = (part: Partial<NewIncident>) => setIncident({ ...incident, ...part });

  async function submit(event: FormEvent) {
    event.preventDefault();
    const created = await register.mutateAsync({
      ...incident,
      detectedAt: fromInputValue(incident.detectedAt),
    });
    await navigate(`/incidents/${created.id}`);
  }

  return (
    <form className="card form" onSubmit={(event) => void submit(event).catch(() => {})}>
      <h2>New incident</h2>
      <Field label="Title">
        <input
          required
          autoFocus
          maxLength={200}
          value={incident.title}
          onChange={(event) => change({ title: event.target.value })}
        />
      </Field>
      <div className="columns">
        <Field label="Category">
          <Select
            value={incident.category}
            options={categoryLabels}
            onChange={(category) => change({ category })}
          />
        </Field>
        <Field label="Detected at">
          <input
            type="datetime-local"
            required
            value={incident.detectedAt}
            onChange={(event) => change({ detectedAt: event.target.value })}
          />
        </Field>
      </div>
      <Field label="Affected services" hint="For example: webshop, e-mail, production line 2">
        <input
          required
          value={incident.affectedServices}
          onChange={(event) => change({ affectedServices: event.target.value })}
        />
      </Field>
      <Field label="What happened?">
        <textarea
          required
          rows={4}
          value={incident.description}
          onChange={(event) => change({ description: event.target.value })}
        />
      </Field>
      <ErrorMessage error={register.error} />
      <div className="buttons">
        <button className="primary" disabled={register.isPending}>
          Register
        </button>
        <button type="button" onClick={onCancel}>
          Cancel
        </button>
      </div>
    </form>
  );
}
