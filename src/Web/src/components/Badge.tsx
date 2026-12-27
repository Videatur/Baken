import type { MilestoneStatus, RiskLevel } from '../api/types';

export type Tone = 'neutral' | 'good' | 'warning' | 'bad';

/** Each tone has its own sign, so it can be told apart without seeing the colour. */
const signs: Record<Tone, string> = { neutral: '○', good: '✓', warning: '!', bad: '✕' };

export function Badge({ tone, children }: { tone: Tone; children: string }) {
  return (
    <span className={`badge badge-${tone}`}>
      <span aria-hidden="true">{signs[tone]}</span> {children}
    </span>
  );
}

export const milestoneTones: Record<MilestoneStatus, Tone> = {
  Waiting: 'neutral',
  Open: 'warning',
  Overdue: 'bad',
  Submitted: 'good',
  SubmittedLate: 'bad',
};

export const riskTones: Record<RiskLevel, Tone> = {
  Unknown: 'neutral',
  Low: 'good',
  Medium: 'warning',
  High: 'bad',
};
