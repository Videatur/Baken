import { cleanup, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { Questionnaire } from '../api/types';
import { roles } from '../auth/session';
import { renderPage, stubApi } from '../testing/fixtures';
import { QuestionnairePage } from './QuestionnairePage';

const questionnaire: Questionnaire = {
  askedBy: 'Bakkerij Janssens',
  supplierName: 'Cloudhuis',
  expiresAt: '2026-04-01T00:00:00Z',
  questions: [{ code: 'MFA', text: 'Do you use multi-factor authentication?' }],
};

const open = (path: string) => renderPage(<QuestionnairePage />, { path, role: roles.officer });

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('QuestionnairePage', () => {
  it('sends the answers with the token in a header, never in the address', async () => {
    const api = stubApi({
      'GET /api/questionnaires/tenant-1': questionnaire,
      'POST /api/questionnaires/tenant-1': null,
    });
    open('/questionnaire#tenant-1/secret');

    await userEvent.click(await screen.findByLabelText('Partially'));
    await userEvent.type(screen.getByLabelText('Your name'), 'Els');
    await userEvent.click(screen.getByRole('button', { name: 'Send answers' }));

    expect(await screen.findByText('Thank you')).toBeTruthy();
    const [url, options] = api.mock.calls.at(-1)!;
    expect(url).not.toContain('secret');
    expect(options?.headers).toMatchObject({ 'X-Questionnaire-Token': 'secret' });
    expect(JSON.parse(options!.body as string)).toEqual({
      answers: { MFA: 'Partially' },
      respondentName: 'Els',
      remarks: '',
    });
  });

  it("doesn't reveal why a link can't be used", async () => {
    stubApi({});
    open('/questionnaire#tenant-1/wrong');

    expect(await screen.findByText("This link can't be used")).toBeTruthy();
  });
});
