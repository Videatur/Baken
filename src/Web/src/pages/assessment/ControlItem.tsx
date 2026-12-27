import { type FormEvent, useState } from 'react';
import type { Control, ControlAnswer } from '../../api/types';
import { useChange } from '../../api/useApi';
import { Badge } from '../../components/Badge';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Checkbox, Field } from '../../components/Field';
import { formatDay } from '../../lib/dates';
import { maturityLevels } from '../../lib/labels';
import { EvidenceList } from './EvidenceList';

/** One control: how mature it is on paper and in practice, with the files that prove it. */
export function ControlItem({ control, editable }: { control: Control; editable: boolean }) {
  return (
    <article className="control">
      <div className="split">
        <h3>
          <span className="code">{control.code}</span> {control.title}
        </h3>
        <ControlBadge control={control} />
      </div>
      <p className="muted">
        {control.keyMeasure && <strong>Key measure. </strong>}
        Evidence: {control.evidenceHint}
      </p>
      <AnswerForm control={control} editable={editable} />
      <EvidenceList controlCode={control.code} />
    </article>
  );
}

function ControlBadge({ control }: { control: Control }) {
  if (!control.answer) return <Badge tone="neutral">Not answered</Badge>;
  if (!control.answer.isApplicable) return <Badge tone="neutral">Not applicable</Badge>;
  return control.meetsTarget ? <Badge tone="good">On target</Badge> : <Badge tone="bad">Below target</Badge>;
}

const emptyAnswer: ControlAnswer = { isApplicable: true, documentation: 1, implementation: 1, notes: '' };

function AnswerForm({ control, editable }: { control: Control; editable: boolean }) {
  const [answer, setAnswer] = useState<ControlAnswer>(control.answer ?? emptyAnswer);
  const save = useChange((api, input: ControlAnswer) =>
    api.put(`/assessments/current/answers/${control.code}`, input),
  );

  const change = (part: Partial<ControlAnswer>) => setAnswer({ ...answer, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    save.mutate(withoutScoresIfNotApplicable(answer));
  }

  return (
    <form className="form" onSubmit={submit}>
      <fieldset disabled={!editable}>
        <div className="columns">
          <LevelField
            label="Documentation"
            value={answer.documentation}
            disabled={!answer.isApplicable}
            onChange={(documentation) => change({ documentation })}
          />
          <LevelField
            label="Implementation"
            value={answer.implementation}
            disabled={!answer.isApplicable}
            onChange={(implementation) => change({ implementation })}
          />
          <Field label="Notes">
            <input
              value={answer.notes ?? ''}
              required={!answer.isApplicable}
              placeholder={answer.isApplicable ? '' : 'Why not applicable?'}
              onChange={(event) => change({ notes: event.target.value })}
            />
          </Field>
        </div>
        <Checkbox
          label="Not applicable to us"
          checked={!answer.isApplicable}
          onChange={(notApplicable) => change({ isApplicable: !notApplicable })}
        />
      </fieldset>
      <ErrorMessage error={save.error} />
      <div className="split">
        {editable && <button disabled={save.isPending}>Save answer</button>}
        {control.answer && (
          <span className="muted">
            {control.answer.answeredBy}, {formatDay(control.answer.answeredAt)}
          </span>
        )}
      </div>
    </form>
  );
}

function withoutScoresIfNotApplicable(answer: ControlAnswer): ControlAnswer {
  return {
    isApplicable: answer.isApplicable,
    documentation: answer.isApplicable ? (answer.documentation ?? 1) : null,
    implementation: answer.isApplicable ? (answer.implementation ?? 1) : null,
    notes: answer.notes,
  };
}

function LevelField({
  label,
  value,
  disabled,
  onChange,
}: {
  label: string;
  value: number | null;
  disabled: boolean;
  onChange: (value: number) => void;
}) {
  return (
    <Field label={label}>
      <select
        value={value ?? 1}
        disabled={disabled}
        onChange={(event) => onChange(Number(event.target.value))}
      >
        {maturityLevels.map((level) => (
          <option key={level.value} value={level.value}>
            {level.label}
          </option>
        ))}
      </select>
    </Field>
  );
}
