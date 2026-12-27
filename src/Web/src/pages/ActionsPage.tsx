import { useQuery } from '@tanstack/react-query';
import { type FormEvent, useState } from 'react';
import type { ActionStatus, ActionUpdate, ImprovementAction } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { Badge, type Tone } from '../components/Badge';
import { ErrorMessage } from '../components/ErrorMessage';
import { Field, Select } from '../components/Field';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { formatDay } from '../lib/dates';
import { actionStatusLabels } from '../lib/labels';

const statusTones: Record<ActionStatus, Tone> = { Open: 'neutral', InProgress: 'warning', Done: 'good' };

export function ActionsPage() {
  const api = useApi();
  const editable = can.manageCompliance(useSession());
  const actions = useQuery({
    queryKey: ['actions'],
    queryFn: () => api.get<ImprovementAction[]>('/actions'),
  });
  const plan = useChange((client) => client.post<{ created: number }>('/actions/from-gaps'));

  return (
    <>
      <PageHeader title="Action plan" intro="One action for every control that is below target.">
        {editable && (
          <button className="primary" disabled={plan.isPending} onClick={() => plan.mutate()}>
            Add actions for all gaps
          </button>
        )}
      </PageHeader>
      <ErrorMessage error={plan.error} />
      {plan.data && (
        <p className="notice" role="status">
          {plan.data.created === 0
            ? 'Every gap already has an action.'
            : `${plan.data.created} actions added.`}
        </p>
      )}
      <Loaded query={actions}>{(list) => <ActionTable actions={list} editable={editable} />}</Loaded>
    </>
  );
}

function ActionTable({ actions, editable }: { actions: ImprovementAction[]; editable: boolean }) {
  const [editingId, setEditingId] = useState<string | null>(null);
  if (actions.length === 0) return <p className="muted">No actions yet.</p>;
  return (
    <div className="card table-card">
      <table>
        <thead>
          <tr>
            <th>Control</th>
            <th>Action</th>
            <th>Owner</th>
            <th>Due</th>
            <th>Status</th>
            {editable && <th aria-label="Edit" />}
          </tr>
        </thead>
        <tbody>
          {actions.map((action) =>
            action.id === editingId ? (
              <tr key={action.id}>
                <td colSpan={6}>
                  <ActionForm action={action} onDone={() => setEditingId(null)} />
                </td>
              </tr>
            ) : (
              <ActionRow
                key={action.id}
                action={action}
                onEdit={editable ? () => setEditingId(action.id) : undefined}
              />
            ),
          )}
        </tbody>
      </table>
    </div>
  );
}

function ActionRow({ action, onEdit }: { action: ImprovementAction; onEdit?: () => void }) {
  return (
    <tr>
      <td className="code">{action.controlCode}</td>
      <td>{action.title}</td>
      <td>{action.owner ?? <span className="muted">Nobody yet</span>}</td>
      <td className="nowrap">{formatDay(action.dueOn)}</td>
      <td>
        {action.isLate ? (
          <Badge tone="bad">Late</Badge>
        ) : (
          <Badge tone={statusTones[action.status]}>{actionStatusLabels[action.status]}</Badge>
        )}
      </td>
      {onEdit && (
        <td>
          <button onClick={onEdit}>Edit</button>
        </td>
      )}
    </tr>
  );
}

function ActionForm({ action, onDone }: { action: ImprovementAction; onDone: () => void }) {
  const [update, setUpdate] = useState<ActionUpdate>({
    title: action.title,
    owner: action.owner,
    dueOn: action.dueOn,
    status: action.status,
  });
  const save = useChange((api, input: ActionUpdate) => api.put(`/actions/${action.id}`, input));

  const change = (part: Partial<ActionUpdate>) => setUpdate({ ...update, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    save.mutate(update, { onSuccess: onDone });
  }

  return (
    <form className="form" onSubmit={submit}>
      <Field label={`Action for ${action.controlCode}`}>
        <input required value={update.title} onChange={(event) => change({ title: event.target.value })} />
      </Field>
      <div className="columns">
        <Field label="Owner">
          <input
            value={update.owner ?? ''}
            onChange={(event) => change({ owner: event.target.value || null })}
          />
        </Field>
        <Field label="Due">
          <input
            type="date"
            required
            value={update.dueOn}
            onChange={(event) => change({ dueOn: event.target.value })}
          />
        </Field>
        <Field label="Status">
          <Select
            value={update.status}
            options={actionStatusLabels}
            onChange={(status) => change({ status })}
          />
        </Field>
      </div>
      <ErrorMessage error={save.error} />
      <div className="buttons">
        <button className="primary" disabled={save.isPending}>
          Save
        </button>
        <button type="button" onClick={onDone}>
          Cancel
        </button>
      </div>
    </form>
  );
}
