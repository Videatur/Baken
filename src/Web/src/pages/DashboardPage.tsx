import { useQuery } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { Link } from 'react-router';
import type { Dashboard, IncidentSummary } from '../api/types';
import { useApi } from '../api/useApi';
import { Badge, milestoneTones } from '../components/Badge';
import { Countdown } from '../components/Countdown';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { ScoreMeter } from '../components/ScoreMeter';
import { formatMoment } from '../lib/dates';
import { milestoneLabels, significanceLabels, stageLabels } from '../lib/labels';

/** The first page: what needs attention today. */
export function DashboardPage() {
  const api = useApi();
  const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: () => api.get<Dashboard>('/dashboard') });

  return (
    <>
      <PageHeader title="Overview" intro="Where your company stands with NIS2 today." />
      <Loaded query={dashboard}>
        {(data) => (
          <>
            <OpenIncidents incidents={data.openIncidents} />
            <div className="tiles">
              <AssessmentTile assessment={data.assessment} />
              <Tile title="Action plan" to="/actions" value={data.openActions} unit="open actions">
                {data.lateActions > 0 ? (
                  <Badge tone="bad">{`${data.lateActions} late`}</Badge>
                ) : (
                  <Badge tone="good">Nothing late</Badge>
                )}
              </Tile>
              <Tile title="Suppliers" to="/suppliers" value={data.supplierCount} unit="in the register">
                <SupplierBadge highRisk={data.highRiskSuppliers} unrated={data.unratedSuppliers} />
              </Tile>
            </div>
          </>
        )}
      </Loaded>
    </>
  );
}

function OpenIncidents({ incidents }: { incidents: IncidentSummary[] }) {
  return (
    <section className="card">
      <h2>Open incidents</h2>
      {incidents.length === 0 ? (
        <p className="muted">
          No open incidents. <Link to="/incidents">Register one</Link> as soon as something looks wrong.
        </p>
      ) : (
        <ul className="rows">
          {incidents.map((incident) => (
            <li key={incident.id}>
              <div>
                <Link to={`/incidents/${incident.id}`}>
                  <strong>{incident.reference}</strong> {incident.title}
                </Link>
                <div className="muted">Detected {formatMoment(incident.detectedAt)}</div>
              </div>
              <NextStep incident={incident} />
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

function NextStep({ incident }: { incident: IncidentSummary }) {
  const deadline = incident.nextDeadline;
  if (!deadline?.dueAt) {
    const undecided = incident.significance === 'Undecided';
    return (
      <Badge tone={undecided ? 'warning' : 'neutral'}>{significanceLabels[incident.significance]}</Badge>
    );
  }
  return (
    <div className="next-step">
      <Badge tone={milestoneTones[deadline.status]}>
        {`${stageLabels[deadline.stage]}: ${milestoneLabels[deadline.status].toLowerCase()}`}
      </Badge>
      <strong>
        <Countdown dueAt={deadline.dueAt} />
      </strong>
    </div>
  );
}

function AssessmentTile({ assessment }: { assessment: Dashboard['assessment'] }) {
  if (!assessment) {
    return (
      <Tile title="Self-assessment" to="/assessment" value="None" unit="started yet">
        <Badge tone="warning">To do</Badge>
      </Tile>
    );
  }
  return (
    <Tile
      title="Self-assessment"
      to="/assessment"
      value={assessment.total.toFixed(2)}
      unit="of 5, CyFun Basic"
    >
      <ScoreMeter score={assessment.total} target={assessment.target} label="Total score" />
      <Badge tone={assessment.passes ? 'good' : 'bad'}>
        {assessment.passes ? 'Target reached' : `${assessment.failingKeyMeasures} key measures below target`}
      </Badge>
      <span className="muted">
        {assessment.answeredCount} of {assessment.controlCount} controls answered
      </span>
    </Tile>
  );
}

function SupplierBadge({ highRisk, unrated }: { highRisk: number; unrated: number }) {
  if (highRisk > 0) return <Badge tone="bad">{`${highRisk} high risk`}</Badge>;
  if (unrated > 0) return <Badge tone="warning">{`${unrated} not rated yet`}</Badge>;
  return <Badge tone="good">No high risks</Badge>;
}

interface TileProps {
  title: string;
  to: string;
  value: string | number;
  unit: string;
  children: ReactNode;
}

function Tile({ title, to, value, unit, children }: TileProps) {
  return (
    <section className="card tile">
      <h2>
        <Link to={to}>{title}</Link>
      </h2>
      <p>
        <span className="figure">{value}</span> <span className="muted">{unit}</span>
      </p>
      {children}
    </section>
  );
}
