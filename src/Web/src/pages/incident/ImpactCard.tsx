import { type FormEvent, useState } from 'react';
import type { ImpactFacts, IncidentDetails } from '../../api/types';
import { useChange } from '../../api/useApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Checkbox, Field } from '../../components/Field';

interface CardProps {
  incident: IncidentDetails;
  editable: boolean;
}

/** The facts the CCB's criteria are about. They can be corrected as long as the incident is open. */
export function ImpactCard({ incident, editable }: CardProps) {
  const [facts, setFacts] = useState(incident.impact);
  const save = useChange((api, input: ImpactFacts) =>
    api.put(`/incidents/${incident.summary.id}/impact`, input),
  );

  const change = (part: Partial<ImpactFacts>) => setFacts({ ...facts, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    save.mutate(facts);
  }

  return (
    <form className="card form" onSubmit={submit}>
      <h2>Impact</h2>
      <fieldset disabled={!editable}>
        <div className="columns">
          <UsersAffected
            value={facts.usersAffectedPercent}
            onChange={(usersAffectedPercent) => change({ usersAffectedPercent })}
          />
          <NumberField
            label="Unavailable (minutes)"
            value={facts.unavailableMinutes}
            onChange={(unavailableMinutes) => change({ unavailableMinutes })}
          />
          <NumberField
            label="Direct loss (EUR)"
            value={facts.financialLossEur}
            onChange={(financialLossEur) => change({ financialLossEur })}
          />
        </div>
        <Checkbox
          label="We suspect an unlawful or malicious act"
          checked={facts.suspectedMalicious}
          onChange={(suspectedMalicious) => change({ suspectedMalicious })}
        />
        <Checkbox
          label="Operations are severely disrupted"
          checked={facts.severeOperationalDisruption}
          onChange={(severeOperationalDisruption) => change({ severeOperationalDisruption })}
        />
        <Checkbox
          label="Trade secrets were stolen"
          checked={facts.tradeSecretsStolen}
          onChange={(tradeSecretsStolen) => change({ tradeSecretsStolen })}
        />
        <Checkbox
          label="Others suffered considerable damage"
          checked={facts.considerableDamageToOthers}
          onChange={(considerableDamageToOthers) => change({ considerableDamageToOthers })}
        />
        <Checkbox
          label="Other countries may be affected"
          checked={facts.crossBorderImpact}
          onChange={(crossBorderImpact) => change({ crossBorderImpact })}
        />
        <Checkbox
          label="Personal data is involved"
          checked={facts.personalDataInvolved}
          onChange={(personalDataInvolved) => change({ personalDataInvolved })}
        />
      </fieldset>
      {facts.personalDataInvolved && <GdprNotice />}
      <ErrorMessage error={save.error} />
      {editable && (
        <div className="buttons">
          <button disabled={save.isPending}>Save impact</button>
        </div>
      )}
    </form>
  );
}

function GdprNotice() {
  return (
    <p className="notice">
      The GDPR has its own deadline: a personal data breach that puts people at risk goes to the Data
      Protection Authority within 72 hours. That is a separate notification, Baken doesn't track it.
    </p>
  );
}

/** Unknown is an answer too: the CCB then looks at the duration alone. */
function UsersAffected({
  value,
  onChange,
}: {
  value: number | null;
  onChange: (value: number | null) => void;
}) {
  return (
    <Field label="Users affected (%)" hint="Leave empty if unknown">
      <input
        type="number"
        min={0}
        max={100}
        step="any"
        value={value ?? ''}
        onChange={(event) => onChange(event.target.value === '' ? null : event.target.valueAsNumber)}
      />
    </Field>
  );
}

function NumberField({
  label,
  value,
  onChange,
}: {
  label: string;
  value: number;
  onChange: (value: number) => void;
}) {
  return (
    <Field label={label}>
      <input
        type="number"
        min={0}
        value={value}
        onFocus={(event) => event.target.select()}
        onChange={(event) => onChange(event.target.valueAsNumber || 0)}
      />
    </Field>
  );
}
