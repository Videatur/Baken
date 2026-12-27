import { type FormEvent, useState } from 'react';
import type { IncidentDetails } from '../../api/types';
import { useChange } from '../../api/useApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Field } from '../../components/Field';
import { formatMoment, fromInputValue, toInputValue } from '../../lib/dates';
import { criterionLabels } from '../../lib/labels';

interface Decision {
  isSignificant: boolean;
  awareAt: string | null;
  rationale: string;
}

/** Baken shows which criteria are met, a person decides: the reason is kept for the authority. */
export function SignificanceCard({ incident, editable }: { incident: IncidentDetails; editable: boolean }) {
  return (
    <section className="card">
      <h2>Is it significant?</h2>
      <Advice incident={incident} />
      {incident.significanceRationale && (
        <blockquote>
          {incident.significanceRationale}
          {incident.awareAt && (
            <footer className="muted">Aware since {formatMoment(incident.awareAt)}</footer>
          )}
        </blockquote>
      )}
      {/* The key makes the suggested answer follow the criteria when the impact changes. */}
      {editable && incident.summary.significance !== 'Significant' && (
        <DecisionForm key={incident.criteriaMet.join()} incident={incident} />
      )}
    </section>
  );
}

function Advice({ incident: { criteriaMet, financialLossThresholdEur } }: { incident: IncidentDetails }) {
  if (criteriaMet.length === 0) {
    return (
      <p>
        None of the CCB's criteria is met with the impact as it is now. The financial threshold for your
        company is EUR {financialLossThresholdEur.toLocaleString('en-GB')}.
      </p>
    );
  }
  return (
    <div className="notice">
      These criteria of the CCB are met, so the incident probably has to be notified:
      <ul>
        {criteriaMet.map((criterion) => (
          <li key={criterion}>{criterionLabels[criterion]}</li>
        ))}
      </ul>
    </div>
  );
}

function DecisionForm({ incident }: { incident: IncidentDetails }) {
  const [isSignificant, setIsSignificant] = useState(incident.criteriaMet.length > 0);
  const [awareAt, setAwareAt] = useState(() => toInputValue(new Date(incident.summary.detectedAt)));
  const [rationale, setRationale] = useState('');
  const decide = useChange((api, input: Decision) =>
    api.put(`/incidents/${incident.summary.id}/significance`, input),
  );

  function submit(event: FormEvent) {
    event.preventDefault();
    decide.mutate({ isSignificant, awareAt: isSignificant ? fromInputValue(awareAt) : null, rationale });
  }

  return (
    <form className="form" onSubmit={submit}>
      <div className="choices" role="radiogroup" aria-label="Decision">
        <label>
          <input
            type="radio"
            name="decision"
            checked={isSignificant}
            onChange={() => setIsSignificant(true)}
          />
          Significant: notify the CCB
        </label>
        <label>
          <input
            type="radio"
            name="decision"
            checked={!isSignificant}
            onChange={() => setIsSignificant(false)}
          />
          Not significant
        </label>
      </div>
      {isSignificant && (
        <Field
          label="Aware since"
          hint="The moment you were reasonably certain that this was a significant incident. The deadlines start here."
        >
          <input
            type="datetime-local"
            required
            value={awareAt}
            onChange={(event) => setAwareAt(event.target.value)}
          />
        </Field>
      )}
      <Field label="Why?">
        <textarea
          required
          rows={2}
          value={rationale}
          onChange={(event) => setRationale(event.target.value)}
        />
      </Field>
      <ErrorMessage error={decide.error} />
      <div className="buttons">
        <button className="primary" disabled={decide.isPending}>
          Record decision
        </button>
      </div>
    </form>
  );
}
