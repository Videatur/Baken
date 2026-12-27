import type { IncidentDetails, Milestone } from '../../api/types';
import { Badge, milestoneTones } from '../../components/Badge';
import { Countdown } from '../../components/Countdown';
import { formatMoment } from '../../lib/dates';
import { milestoneLabels, stageLabels } from '../../lib/labels';

/** The legal deadlines of a significant incident, and the reminders that were e-mailed about them. */
export function DeadlinesCard({ incident }: { incident: IncidentDetails }) {
  return (
    <section className="card">
      <h2>Legal deadlines</h2>
      {incident.awareAt && <p className="muted">Counted from {formatMoment(incident.awareAt)}</p>}
      <ol className="timeline">
        {incident.milestones.map((milestone) => (
          <MilestoneItem key={milestone.stage} milestone={milestone} />
        ))}
      </ol>
      {incident.reminders.length > 0 && (
        <details>
          <summary>{incident.reminders.length} reminders sent</summary>
          <ul className="plain">
            {incident.reminders.map((reminder) => (
              <li key={`${reminder.stage}-${reminder.kind}-${reminder.sentAt}`} className="muted">
                {formatMoment(reminder.sentAt)}: {stageLabels[reminder.stage]}, {reminder.kind.toLowerCase()}
              </li>
            ))}
          </ul>
        </details>
      )}
    </section>
  );
}

function MilestoneItem({ milestone: { stage, status, dueAt, submittedAt } }: { milestone: Milestone }) {
  return (
    <li>
      <div className="split">
        <strong>{stageLabels[stage]}</strong>
        <Badge tone={milestoneTones[status]}>{milestoneLabels[status]}</Badge>
      </div>
      {dueAt && <div className="muted">Due {formatMoment(dueAt)}</div>}
      {submittedAt && <div className="muted">Sent {formatMoment(submittedAt)}</div>}
      {dueAt && !submittedAt && (
        <div className="countdown">
          <Countdown dueAt={dueAt} />
        </div>
      )}
      {status === 'Waiting' && <div className="muted">Starts after the previous report</div>}
    </li>
  );
}
