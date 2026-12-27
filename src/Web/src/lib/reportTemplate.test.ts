import { describe, expect, it } from 'vitest';
import { significantIncident } from '../testing/fixtures';
import { draftReport } from './reportTemplate';

describe('draftReport', () => {
  it('keeps the early warning short: what the law asks for within 24 hours', () => {
    const draft = draftReport('EarlyWarning', significantIncident);

    expect(draft).toContain('Suspected unlawful or malicious act: yes');
    expect(draft).toContain('Possible cross-border impact: no');
    expect(draft).not.toContain('Severity and impact');
  });

  it('adds the severity and the indicators of compromise to the notification', () => {
    const draft = draftReport('IncidentNotification', significantIncident);

    expect(draft).toContain('unknown share of users affected, service unavailable for 90 minutes');
    expect(draft).toContain('Indicators of compromise');
  });

  it('ends with the root cause in the final report', () => {
    const resolved = { ...significantIncident, rootCause: 'A VPN account without MFA' };

    expect(draftReport('FinalReport', resolved)).toContain('Root cause: A VPN account without MFA');
  });
});
