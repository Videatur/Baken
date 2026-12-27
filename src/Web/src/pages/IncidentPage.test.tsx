import { cleanup, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { type Role, roles } from '../auth/session';
import { renderPage, significantIncident, stubApi } from '../testing/fixtures';
import { IncidentPage } from './IncidentPage';

const incidentUrl = '/api/incidents/incident-1';

function openIncident(role: Role) {
  renderPage(
    <Routes>
      <Route path="/incidents/:id" element={<IncidentPage />} />
    </Routes>,
    { path: '/incidents/incident-1', role },
  );
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('IncidentPage', () => {
  it('lets the responder record the report that is due next', async () => {
    const api = stubApi({
      [`GET ${incidentUrl}`]: significantIncident,
      [`POST ${incidentUrl}/reports`]: null,
    });
    openIncident(roles.responder);

    await userEvent.type(await screen.findByLabelText('Reference of the CCB'), 'CCB-42');
    await userEvent.click(screen.getByRole('button', { name: 'Record report' }));

    const post = api.mock.calls.find(([, options]) => options?.method === 'POST');
    expect(JSON.parse(post![1]!.body as string)).toMatchObject({
      stage: 'EarlyWarning',
      authorityReference: 'CCB-42',
    });
  });

  it('shows the auditor the incident without any way to change it', async () => {
    stubApi({ [`GET ${incidentUrl}`]: significantIncident });
    openIncident(roles.auditor);

    expect(await screen.findByText('Legal deadlines')).toBeTruthy();
    expect(screen.queryAllByRole('button')).toEqual([]);
  });

  it('points at the GDPR when personal data is involved', async () => {
    const breach = {
      ...significantIncident,
      impact: { ...significantIncident.impact, personalDataInvolved: true },
    };
    stubApi({ [`GET ${incidentUrl}`]: breach });
    openIncident(roles.responder);

    expect(await screen.findByText(/Data Protection Authority within 72 hours/)).toBeTruthy();
  });
});
