import { type FormEvent, useState } from 'react';
import type { IncidentDetails, IncidentReport, ReportStage } from '../../api/types';
import { useChange } from '../../api/useApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Field, Select } from '../../components/Field';
import { formatMoment, fromInputValue, toInputValue } from '../../lib/dates';
import { stageLabels } from '../../lib/labels';
import { draftReport } from '../../lib/reportTemplate';

const portalUrl = 'https://notif.safeonweb.be';

interface NewReport {
  stage: ReportStage;
  submittedAt: string;
  authorityReference: string;
  content: string;
}

/** What was reported to the CCB. The portal has no API, so sending is done there and recorded here. */
export function ReportsCard({ incident, editable }: { incident: IncidentDetails; editable: boolean }) {
  return (
    <section className="card">
      <h2>Reports to the CCB</h2>
      {incident.reports.length === 0 && <p className="muted">Nothing reported yet.</p>}
      {incident.reports.map((report) => (
        <Report key={`${report.stage}-${report.submittedAt}`} report={report} />
      ))}
      {/* The key gives an empty form with the next stage after each recorded report. */}
      {editable && <ReportForm key={incident.reports.length} incident={incident} />}
    </section>
  );
}

function Report({ report }: { report: IncidentReport }) {
  return (
    <details>
      <summary>
        <strong>{stageLabels[report.stage]}</strong>, sent {formatMoment(report.submittedAt)} by{' '}
        {report.submittedBy}
        {report.authorityReference && `, reference ${report.authorityReference}`}
      </summary>
      <p className="prose">{report.content}</p>
    </details>
  );
}

function ReportForm({ incident }: { incident: IncidentDetails }) {
  const [report, setReport] = useState<NewReport>(() => {
    const stage = incident.summary.nextDeadline?.stage ?? 'EarlyWarning';
    return {
      stage,
      submittedAt: toInputValue(new Date()),
      authorityReference: '',
      content: draftReport(stage, incident),
    };
  });
  const record = useChange((api, input: NewReport) =>
    api.post(`/incidents/${incident.summary.id}/reports`, input),
  );

  const change = (part: Partial<NewReport>) => setReport({ ...report, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    record.mutate({ ...report, submittedAt: fromInputValue(report.submittedAt) });
  }

  return (
    <form className="form" onSubmit={submit}>
      <h3>Record a report</h3>
      <p>
        Complete the draft, send it through the{' '}
        <a href={portalUrl} target="_blank" rel="noreferrer">
          CCB's notification portal
        </a>{' '}
        and record it here.
      </p>
      <div className="columns">
        <Field label="Report">
          <Select
            value={report.stage}
            options={stageLabels}
            onChange={(stage) => change({ stage, content: draftReport(stage, incident) })}
          />
        </Field>
        <Field label="Sent at">
          <input
            type="datetime-local"
            required
            value={report.submittedAt}
            onChange={(event) => change({ submittedAt: event.target.value })}
          />
        </Field>
        <Field label="Reference of the CCB">
          <input
            value={report.authorityReference}
            onChange={(event) => change({ authorityReference: event.target.value })}
          />
        </Field>
      </div>
      <Field label="Content">
        <textarea
          required
          rows={9}
          value={report.content}
          onChange={(event) => change({ content: event.target.value })}
        />
      </Field>
      <ErrorMessage error={record.error} />
      <div className="buttons">
        <button className="primary" disabled={record.isPending}>
          Record report
        </button>
      </div>
    </form>
  );
}
