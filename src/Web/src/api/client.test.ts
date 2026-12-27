import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiClient, ApiError } from './client';

const client = new ApiClient(() => Promise.resolve({ 'X-Demo-Role': 'Compliance.Officer' }));

function answerWith(body: string | null, status: number) {
  const fetchMock = vi.fn<typeof fetch>(() => Promise.resolve(new Response(body, { status })));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

afterEach(() => vi.unstubAllGlobals());

describe('ApiClient', () => {
  it('signs every request', async () => {
    const fetchMock = answerWith('[]', 200);

    await client.get('/incidents');

    const [url, options] = fetchMock.mock.calls[0]!;
    expect(url).toBe('/api/incidents');
    expect(options?.headers).toMatchObject({ 'X-Demo-Role': 'Compliance.Officer' });
  });

  it('accepts an answer without content', async () => {
    answerWith(null, 204);

    await expect(client.put('/organisation', {})).resolves.toBeUndefined();
  });

  it('passes on the explanation of the API', async () => {
    answerWith(JSON.stringify({ detail: 'The early warning was already recorded.' }), 409);

    await expect(client.post('/incidents/1/reports', {})).rejects.toEqual(
      new ApiError(409, 'The early warning was already recorded.'),
    );
  });

  it('explains a refusal without a body in plain words', async () => {
    answerWith(null, 403);

    await expect(client.get('/audit')).rejects.toThrow("Your role doesn't allow this.");
  });

  it('treats "not found" as "nothing yet" when finding', async () => {
    answerWith(null, 404);

    await expect(client.find('/organisation')).resolves.toBeNull();
  });

  it('does not hide other errors when finding', async () => {
    answerWith(null, 500);

    await expect(client.find('/organisation')).rejects.toBeInstanceOf(ApiError);
  });
});
