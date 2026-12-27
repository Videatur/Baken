import { useQuery } from '@tanstack/react-query';
import type { Assessment, AssessmentCategory } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { Badge } from '../components/Badge';
import { ErrorMessage } from '../components/ErrorMessage';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { ScoreMeter } from '../components/ScoreMeter';
import { formatDay } from '../lib/dates';
import { ControlItem } from './assessment/ControlItem';

/** The CyberFundamentals self-assessment: a score per control, grouped by category. */
export function AssessmentPage() {
  const api = useApi();
  const session = useSession();
  const assessment = useQuery({
    queryKey: ['assessment'],
    queryFn: () => api.find<Assessment>('/assessments/current'),
  });
  const isOfficer = can.manageCompliance(session);

  return (
    <>
      <PageHeader
        title="Self-assessment"
        intro="CyberFundamentals 2025, level Basic, scored like the CCB's own tool."
      >
        {isOfficer && assessment.isSuccess && <AssessmentButtons assessment={assessment.data} />}
      </PageHeader>
      <Loaded query={assessment}>
        {(data) =>
          data ? (
            <AssessmentContent assessment={data} editable={isOfficer && !data.completedAt} />
          ) : (
            <p className="muted">No self-assessment yet.</p>
          )
        }
      </Loaded>
    </>
  );
}

function AssessmentButtons({ assessment }: { assessment: Assessment | null }) {
  const start = useChange((api) => api.post('/assessments'));
  const complete = useChange((api) => api.post('/assessments/current/complete'));

  if (!assessment || assessment.completedAt) {
    return (
      <>
        <ErrorMessage error={start.error} />
        <button className="primary" disabled={start.isPending} onClick={() => start.mutate()}>
          Start self-assessment
        </button>
      </>
    );
  }
  return (
    <>
      <ErrorMessage error={complete.error} />
      <button
        className="primary"
        disabled={complete.isPending || assessment.answeredCount < assessment.controlCount}
        title="Available once every control has an answer"
        onClick={() => complete.mutate()}
      >
        Complete
      </button>
    </>
  );
}

function AssessmentContent({ assessment, editable }: { assessment: Assessment; editable: boolean }) {
  return (
    <>
      <ScoreCard assessment={assessment} />
      {assessment.categories.map((category) => (
        <CategoryCard
          key={category.code}
          category={category}
          target={assessment.target}
          editable={editable}
        />
      ))}
    </>
  );
}

function ScoreCard({ assessment }: { assessment: Assessment }) {
  return (
    <section className="card tile">
      <div className="split">
        <p>
          <span className="figure">{assessment.total.toFixed(2)}</span>{' '}
          <span className="muted">of 5, target {assessment.target}</span>
        </p>
        <Badge tone={assessment.passes ? 'good' : 'bad'}>
          {assessment.passes ? 'Target reached' : 'Target not reached'}
        </Badge>
      </div>
      <ScoreMeter score={assessment.total} target={assessment.target} label="Total score" />
      <p className="muted">
        {assessment.answeredCount} of {assessment.controlCount} controls answered. Every key measure and the
        total need at least {assessment.target}.{' '}
        {assessment.completedAt &&
          `Completed on ${formatDay(assessment.completedAt)}, answers can't change anymore.`}
      </p>
    </section>
  );
}

function CategoryCard({
  category,
  target,
  editable,
}: {
  category: AssessmentCategory;
  target: number;
  editable: boolean;
}) {
  const answered = category.controls.filter((control) => control.answer).length;
  return (
    <details className="card category">
      <summary>
        <span>
          <strong>{category.name}</strong>
          <span className="muted">
            {category.function} {category.code}, {answered} of {category.controls.length} answered
          </span>
        </span>
        <span className="category-score">
          {category.score.toFixed(2)}
          <ScoreMeter score={category.score} target={target} label={category.name} />
        </span>
      </summary>
      {category.controls.map((control) => (
        <ControlItem key={control.code} control={control} editable={editable} />
      ))}
    </details>
  );
}
