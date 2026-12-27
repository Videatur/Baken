import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import type { ReactNode } from 'react';
import { MemoryRouter } from 'react-router';
import { vi } from 'vitest';
import type { IncidentDetails } from '../api/types';
import { SessionContext } from '../auth/SessionContext';
import type { Role } from '../auth/session';

/** A significant incident for which nothing has been reported yet. */
export const significantIncident: IncidentDetails = {
  summary: {
    id: 'incident-1',
    reference: 'INC-2026-0001',
    title: 'Files encrypted on the file server',
    category: 'Ransomware',
    status: 'Investigating',
    significance: 'Significant',
    detectedAt: '2026-03-02T07:00:00Z',
    nextDeadline: { stage: 'EarlyWarning', dueAt: '2026-03-03T08:00:00Z', submittedAt: null, status: 'Open' },
  },
  description: 'Users report files with an unknown extension.',
  affectedServices: 'File server, ERP',
  registeredBy: 'Karim Benali',
  impact: {
    suspectedMalicious: true,
    severeOperationalDisruption: true,
    personalDataInvolved: false,
    crossBorderImpact: false,
    usersAffectedPercent: null,
    unavailableMinutes: 90,
    financialLossEur: 0,
    tradeSecretsStolen: false,
    considerableDamageToOthers: false,
  },
  criteriaMet: ['MaliciousDisruption'],
  financialLossThresholdEur: 250_000,
  significanceRationale: 'The ERP is down.',
  awareAt: '2026-03-02T08:00:00Z',
  resolvedAt: null,
  rootCause: null,
  milestones: [
    { stage: 'EarlyWarning', dueAt: '2026-03-03T08:00:00Z', submittedAt: null, status: 'Open' },
    { stage: 'IncidentNotification', dueAt: '2026-03-05T08:00:00Z', submittedAt: null, status: 'Open' },
    { stage: 'FinalReport', dueAt: null, submittedAt: null, status: 'Waiting' },
  ],
  reports: [],
  notes: [],
  reminders: [],
};

/** Answers every request with the first matching route, as "METHOD path". */
export function stubApi(routes: Record<string, unknown>) {
  const fetchMock = vi.fn<typeof fetch>((url, options) => {
    const body = routes[`${options?.method ?? 'GET'} ${String(url)}`];
    return Promise.resolve(
      body === undefined ? new Response(null, { status: 404 }) : new Response(JSON.stringify(body)),
    );
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

/** Renders a page at an address, signed in with one role. */
export function renderPage(page: ReactNode, { path = '/', role }: { path?: string; role: Role }) {
  const session = { userName: 'Test user', roles: [role], authHeaders: () => Promise.resolve({}) };
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[path]}>
        <SessionContext value={session}>{page}</SessionContext>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}
