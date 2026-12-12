import { describe, expect, it, vi } from 'vitest';
import { getSession } from '../auth/session';
import { signInAs, tokenFor } from '../test/accounts';
import { jsonResponse, neverResponds } from '../test/http';
import { ApiError, apiFetch } from './apiClient';

async function failureOf(promise: Promise<unknown>): Promise<ApiError> {
  const error = await promise.then(
    () => undefined,
    (reason: unknown) => reason,
  );
  expect(error).toBeInstanceOf(ApiError);
  return error as ApiError;
}

describe('apiFetch', () => {
  it('anropar adressen i VITE_API_URL och returnerar svaret', async () => {
    vi.stubEnv('VITE_API_URL', 'https://api.example.test');
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(200, [{ id: '1' }]));
    vi.stubGlobal('fetch', fetchMock);

    const result = await apiFetch('/api/problems');

    expect(fetchMock).toHaveBeenCalledWith(
      'https://api.example.test/api/problems',
      expect.objectContaining({ method: 'GET' }),
    );
    expect(result).toEqual([{ id: '1' }]);
  });

  it('skickar body som JSON', async () => {
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(201, { id: '1' }));
    vi.stubGlobal('fetch', fetchMock);

    await apiFetch('/api/problems', { method: 'POST', body: { location: 'Hytt 7312' } });

    const init = fetchMock.mock.calls[0][1] as RequestInit;
    expect(init.body).toBe('{"location":"Hytt 7312"}');
    expect(new Headers(init.headers).get('Content-Type')).toBe('application/json');
  });

  it('returnerar null vid 204', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));

    await expect(apiFetch('/api/handover-notes/latest')).resolves.toBeNull();
  });

  it('ger valideringsfelen per fält när API:t svarar 400 med ProblemDetails', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        jsonResponse(
          400,
          {
            type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
            title: 'One or more validation errors occurred.',
            status: 400,
            errors: {
              Location: ['Fyll i plats.'],
              Description: ['Beskrivningen får vara högst 500 tecken.'],
            },
          },
          'application/problem+json',
        ),
      ),
    );

    const error = await failureOf(apiFetch('/api/problems', { method: 'POST', body: {} }));

    expect(error.status).toBe(400);
    expect(error.fieldErrors).toEqual({
      location: ['Fyll i plats.'],
      description: ['Beskrivningen får vara högst 500 tecken.'],
    });
    expect(error.message).toBe('Kontrollera de markerade fälten.');
  });

  it('ger fältnamnet utan $. när ProblemDetails anger fältet som JSON-sökväg', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          jsonResponse(
            400,
            { status: 400, errors: { '$.location': ['Fyll i plats.'] } },
            'application/problem+json',
          ),
        ),
    );

    const error = await failureOf(apiFetch('/api/problems', { method: 'POST', body: {} }));

    expect(error.fieldErrors).toEqual({ location: ['Fyll i plats.'] });
  });

  it('släpper igenom avbrottet utan ApiError när anroparen redan har avbrutit', async () => {
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    const controller = new AbortController();
    controller.abort();

    const error = await apiFetch('/api/problems', { signal: controller.signal }).then(
      () => undefined,
      (reason: unknown) => reason,
    );

    expect(error).not.toBeInstanceOf(ApiError);
    expect(error).toHaveProperty('name', 'AbortError');
  });

  it('avbryter anropet och ger ett fel när API:t inte svarar inom tidsgränsen', async () => {
    vi.stubGlobal('fetch', vi.fn(neverResponds));

    const error = await failureOf(apiFetch('/api/problems', { timeoutMs: 20 }));

    expect(error.kind).toBe('timeout');
    expect(error.message).toBe('Servern svarade inte i tid.');
  });

  it('ger ett begripligt fel när servern inte går att nå', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));

    const error = await failureOf(apiFetch('/api/problems'));

    expect(error.kind).toBe('network');
    expect(error.message).toBe('Det gick inte att nå servern.');
  });

  it('skickar Authorization: Bearer med token från sessionen', async () => {
    signInAs('Personal');
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(200, []));
    vi.stubGlobal('fetch', fetchMock);

    await apiFetch('/api/problems');

    const init = fetchMock.mock.calls[0][1] as RequestInit;
    expect(new Headers(init.headers).get('Authorization')).toBe(`Bearer ${tokenFor('Personal')}`);
  });

  it('skickar ingen Authorization-header utan session', async () => {
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(200, []));
    vi.stubGlobal('fetch', fetchMock);

    await apiFetch('/api/public/departures');

    const init = fetchMock.mock.calls[0][1] as RequestInit;
    expect(new Headers(init.headers).has('Authorization')).toBe(false);
  });

  it('skickar varken roll eller enhet: bara token, och body som den är', async () => {
    signInAs('Skiftledare');
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(201, { id: '1' }));
    vi.stubGlobal('fetch', fetchMock);

    await apiFetch('/api/problems', { method: 'POST', body: { location: 'Hytt 7312' } });

    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('http://localhost:5080/api/problems');
    expect([...new Headers(init.headers).keys()]).toEqual([
      'accept',
      'authorization',
      'content-type',
    ]);
    expect(init.body).toBe('{"location":"Hytt 7312"}');
  });

  it('tömmer sessionen när API:t svarar 401 på ett anrop med token', async () => {
    signInAs('Personal');
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(jsonResponse(401, { status: 401 }, 'application/problem+json')),
    );

    const error = await failureOf(apiFetch('/api/problems'));

    expect(error.status).toBe(401);
    expect(getSession()).toBeNull();
  });
});
