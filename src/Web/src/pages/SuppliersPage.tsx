import { useQuery } from '@tanstack/react-query';
import { type FormEvent, useState } from 'react';
import type { Criticality, NewSupplier, Supplier } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { Badge, riskTones } from '../components/Badge';
import { ErrorMessage } from '../components/ErrorMessage';
import { Field, Select } from '../components/Field';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { formatDay } from '../lib/dates';

const criticalityLabels: Record<Criticality, string> = {
  Low: 'Low: we can do without',
  Medium: 'Medium: we notice within days',
  High: 'High: we stop without them',
};

/** The supplier register: how much we depend on each supplier and how well it protects itself. */
export function SuppliersPage() {
  const api = useApi();
  const editable = can.manageCompliance(useSession());
  const [adding, setAdding] = useState(false);
  const suppliers = useQuery({ queryKey: ['suppliers'], queryFn: () => api.get<Supplier[]>('/suppliers') });

  return (
    <>
      <PageHeader title="Suppliers" intro="NIS2 also asks about the security of the companies you depend on.">
        {editable && !adding && (
          <button className="primary" onClick={() => setAdding(true)}>
            Add supplier
          </button>
        )}
      </PageHeader>
      {adding && <SupplierForm onDone={() => setAdding(false)} />}
      <Loaded query={suppliers}>
        {(list) =>
          list.length === 0 ? (
            <p className="muted">No suppliers yet.</p>
          ) : (
            list.map((supplier) => <SupplierCard key={supplier.id} supplier={supplier} editable={editable} />)
          )
        }
      </Loaded>
    </>
  );
}

function SupplierCard({ supplier, editable }: { supplier: Supplier; editable: boolean }) {
  return (
    <section className="card">
      <div className="split">
        <h2>{supplier.name}</h2>
        <Badge tone={riskTones[supplier.risk]}>
          {supplier.risk === 'Unknown' ? 'Risk not rated yet' : `${supplier.risk} risk`}
        </Badge>
      </div>
      <p className="muted">
        {supplier.service}, {supplier.criticality.toLowerCase()} criticality, {supplier.contactEmail}
      </p>
      <QuestionnaireStatus questionnaire={supplier.latestQuestionnaire} />
      {editable && <InvitationButton supplier={supplier} />}
    </section>
  );
}

function QuestionnaireStatus({ questionnaire }: { questionnaire: Supplier['latestQuestionnaire'] }) {
  if (!questionnaire) return <p>No questionnaire sent yet.</p>;
  if (questionnaire.status === 'Waiting') {
    return (
      <p>
        Questionnaire sent on {formatDay(questionnaire.sentAt)}, open until{' '}
        {formatDay(questionnaire.expiresAt)}.
      </p>
    );
  }
  if (questionnaire.status !== 'Answered') {
    return <p>The last questionnaire was {questionnaire.status.toLowerCase()} without an answer.</p>;
  }
  return (
    <details>
      <summary>
        Answered by {questionnaire.respondentName}
        {questionnaire.answeredAt && ` on ${formatDay(questionnaire.answeredAt)}`}
        {questionnaire.score !== null && `, ${questionnaire.score}%`}
      </summary>
      <ul className="answers">
        {questionnaire.answers.map((answer) => (
          <li key={answer.question}>
            {answer.question} <strong>{answer.answer}</strong>
          </li>
        ))}
      </ul>
      {questionnaire.remarks && <blockquote>{questionnaire.remarks}</blockquote>}
    </details>
  );
}

/** The link is shown once: only its hash is stored, so a leaked database doesn't leak working links. */
function InvitationButton({ supplier }: { supplier: Supplier }) {
  const invite = useChange((api) =>
    api.post<{ url: string; expiresAt: string }>(`/suppliers/${supplier.id}/invitations`),
  );

  if (invite.data) {
    return (
      <div className="notice" role="status">
        Send this link to {supplier.contactEmail}. It works once, until {formatDay(invite.data.expiresAt)},
        and is not shown again.
        <input
          readOnly
          aria-label="Questionnaire link"
          value={invite.data.url}
          onFocus={(event) => event.target.select()}
        />
        <button onClick={() => void navigator.clipboard.writeText(invite.data.url)}>Copy link</button>
      </div>
    );
  }
  return (
    <>
      <ErrorMessage error={invite.error} />
      <button disabled={invite.isPending} onClick={() => invite.mutate()}>
        Create questionnaire link
      </button>
    </>
  );
}

function SupplierForm({ onDone }: { onDone: () => void }) {
  const [supplier, setSupplier] = useState<NewSupplier>({
    name: '',
    service: '',
    contactEmail: '',
    criticality: 'Medium',
  });
  const add = useChange((api, input: NewSupplier) => api.post('/suppliers', input));

  const change = (part: Partial<NewSupplier>) => setSupplier({ ...supplier, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    add.mutate(supplier, { onSuccess: onDone });
  }

  return (
    <form className="card form" onSubmit={submit}>
      <h2>New supplier</h2>
      <div className="columns">
        <Field label="Name">
          <input
            required
            autoFocus
            value={supplier.name}
            onChange={(event) => change({ name: event.target.value })}
          />
        </Field>
        <Field label="What do they do for you?">
          <input
            required
            value={supplier.service}
            onChange={(event) => change({ service: event.target.value })}
          />
        </Field>
        <Field label="Contact e-mail">
          <input
            type="email"
            required
            value={supplier.contactEmail}
            onChange={(event) => change({ contactEmail: event.target.value })}
          />
        </Field>
        <Field label="Criticality">
          <Select
            value={supplier.criticality}
            options={criticalityLabels}
            onChange={(criticality) => change({ criticality })}
          />
        </Field>
      </div>
      <ErrorMessage error={add.error} />
      <div className="buttons">
        <button className="primary" disabled={add.isPending}>
          Add
        </button>
        <button type="button" onClick={onDone}>
          Cancel
        </button>
      </div>
    </form>
  );
}
