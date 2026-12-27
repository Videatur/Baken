import { useQuery } from '@tanstack/react-query';
import { useParams } from 'react-router';
import type { IncidentDetails } from '../api/types';
import { useApi } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { formatMoment } from '../lib/dates';
import { categoryLabels, significanceLabels } from '../lib/labels';
import { DeadlinesCard } from './incident/DeadlinesCard';
import { ImpactCard } from './incident/ImpactCard';
import { NotesCard } from './incident/NotesCard';
import { ReportsCard } from './incident/ReportsCard';
import { ResolutionCard } from './incident/ResolutionCard';
import { SignificanceCard } from './incident/SignificanceCard';

/** One incident from the first signs until it is closed, in the order in which the work is done. */
export function IncidentPage() {
  const { id } = useParams();
  const api = useApi();
  const incident = useQuery({
    queryKey: ['incidents', id],
    queryFn: () => api.get<IncidentDetails>(`/incidents/${id}`),
  });

  return <Loaded query={incident}>{(details) => <Incident incident={details} />}</Loaded>;
}

function Incident({ incident }: { incident: IncidentDetails }) {
  const session = useSession();
  const { summary } = incident;
  const editable = can.handleIncidents(session) && summary.status !== 'Closed';

  return (
    <>
      <PageHeader
        title={`${summary.reference} ${summary.title}`}
        intro={`${categoryLabels[summary.category]}, detected ${formatMoment(summary.detectedAt)}, registered by ${incident.registeredBy}`}
      />
      <div className="incident">
        <div>
          <section className="card">
            <h2>Description</h2>
            <p className="prose">{incident.description}</p>
            <dl>
              <dt>Affected services</dt>
              <dd>{incident.affectedServices}</dd>
              <dt>Status</dt>
              <dd>{summary.status}</dd>
              <dt>Significance</dt>
              <dd>{significanceLabels[summary.significance]}</dd>
            </dl>
          </section>
          <ImpactCard incident={incident} editable={editable} />
          <SignificanceCard incident={incident} editable={editable} />
          {summary.significance === 'Significant' && <ReportsCard incident={incident} editable={editable} />}
          <ResolutionCard incident={incident} editable={editable} />
        </div>
        <div>
          {summary.significance === 'Significant' && <DeadlinesCard incident={incident} />}
          <NotesCard incident={incident} editable={editable} />
        </div>
      </div>
    </>
  );
}
