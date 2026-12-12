import { describe, expect, it, vi } from 'vitest';
import { endSession, getSession } from '../auth/session';
import { claimsFor, fakeAccessToken, signInAs, testRefreshToken, tokenFor } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { ApiError, apiFetch } from './apiClient';

// Issue #114: a 401 to a call with the access token renews the pair once and repeats the call.

const apiUrl = 'http://localhost:5080';
const expiredToken = tokenFor('Personal');
const renewedPair = {
  accessToken: fakeAccessToken({ ...claimsFor.Personal, jti: 'renewed' }),
  expiresAt: '2026-12-12T12:15:00+00:00',
  refreshToken: 'pahittad-ny-refresh-token',
};
const problem = { location: 'Hytt 7312', description: 'Dörren går inte att låsa.' };

type FetchCall = [string, RequestInit];

interface Api {
  fetchMock: ReturnType<typeof vi.fn>;
  callsTo: (path: string) => FetchCall[];
}

// A fake API: the problem endpoint answers 401 to the expired token and 201 to the renewed one.
// `refresh` decides what POST /api/auth/refresh answers. A path in `held` answers only when its promise
// is resolved, which lets a test make one call's 401 arrive late. `answerToRenewedToken` is the status
// that the repeated call gets.
function fakeApi(
  refresh: () => Promise<Response> | Response,
  held: Record<string, Promise<void>> = {},
  answerToRenewedToken = 201,
): Api {
  const fetchMock = vi.fn(async (url: string, init: RequestInit) => {
    if (url.endsWith('/api/auth/refresh')) return refresh();
    await held[new URL(url).pathname];
    const authorization = new Headers(init.headers).get('Authorization');
    return authorization === `Bearer ${renewedPair.accessToken}`
      ? jsonResponse(answerToRenewedToken, { id: '1' })
      : jsonResponse(401, { status: 401 }, 'application/problem+json');
  });
  vi.stubGlobal('fetch', fetchMock);
  const calls = () => fetchMock.mock.calls as FetchCall[];
  return { fetchMock, callsTo: (path) => calls().filter(([url]) => url === `${apiUrl}${path}`) };
}

function authorizationOf([, init]: FetchCall): string | null {
  return new Headers(init.headers).get('Authorization');
}

async function failureOf(promise: Promise<unknown>): Promise<ApiError> {
  const error = await promise.then(
    () => undefined,
    (reason: unknown) => reason,
  );
  expect(error).toBeInstanceOf(ApiError);
  return error as ApiError;
}

describe('apiFetch förnyar access token (#114)', () => {
  it('förnyar vid 401 och gör om anropet med samma body, så att det som skrivits i V-3 sparas', async () => {
    signInAs('Personal');
    const api = fakeApi(() => jsonResponse(200, renewedPair));

    const saved = await apiFetch('/api/problems', { method: 'POST', body: problem });

    expect(saved).toEqual({ id: '1' });
    const [first, second] = api.callsTo('/api/problems');
    expect(authorizationOf(first)).toBe(`Bearer ${expiredToken}`);
    expect(authorizationOf(second)).toBe(`Bearer ${renewedPair.accessToken}`);
    expect(second[1].body).toBe(JSON.stringify(problem));
    expect(second[1].method).toBe('POST');
    expect(api.callsTo('/api/problems')).toHaveLength(2);
  });

  it('skickar refresh token i bodyn, utan access token, och sparar det nya paret i sessionen', async () => {
    signInAs('Personal');
    const api = fakeApi(() => jsonResponse(200, renewedPair));

    await apiFetch('/api/problems', { method: 'POST', body: problem });

    const [refreshCall] = api.callsTo('/api/auth/refresh');
    expect(refreshCall[1].method).toBe('POST');
    expect(refreshCall[1].body).toBe(JSON.stringify({ refreshToken: testRefreshToken }));
    expect(authorizationOf(refreshCall)).toBeNull();
    expect(getSession()).toMatchObject({
      accessToken: renewedPair.accessToken,
      refreshToken: renewedPair.refreshToken,
      role: 'Personal',
    });
  });

  it('delar på en enda förnyelse när två anrop får 401 samtidigt', async () => {
    signInAs('Personal');
    let releaseRefresh: () => void = () => undefined;
    const refreshMayAnswer = new Promise<void>((resolve) => (releaseRefresh = resolve));
    const api = fakeApi(async () => {
      await refreshMayAnswer;
      return jsonResponse(200, renewedPair);
    });

    const first = apiFetch('/api/problems', { method: 'POST', body: problem });
    const second = apiFetch('/api/overview');
    // Both calls have got their 401 before the renewal answers.
    await vi.waitFor(() => {
      expect(api.callsTo('/api/problems')).toHaveLength(1);
      expect(api.callsTo('/api/overview')).toHaveLength(1);
      expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    });
    releaseRefresh();
    await Promise.all([first, second]);

    expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    expect(authorizationOf(api.callsTo('/api/problems')[1])).toBe(
      `Bearer ${renewedPair.accessToken}`,
    );
    expect(authorizationOf(api.callsTo('/api/overview')[1])).toBe(
      `Bearer ${renewedPair.accessToken}`,
    );
  });

  it('förnyar inte igen när ett sent 401 kom från en token som redan är utbytt', async () => {
    signInAs('Personal');
    let releaseLate: () => void = () => undefined;
    const lateMayAnswer = new Promise<void>((resolve) => (releaseLate = resolve));
    const api = fakeApi(() => jsonResponse(200, renewedPair), { '/api/overview': lateMayAnswer });

    const late = apiFetch('/api/overview');
    await apiFetch('/api/problems', { method: 'POST', body: problem });
    releaseLate();
    await late;

    expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    expect(authorizationOf(api.callsTo('/api/overview')[1])).toBe(
      `Bearer ${renewedPair.accessToken}`,
    );
  });

  it('förnyar en andra gång när den förnyade tokenen också går ut, med den senaste refresh token', async () => {
    signInAs('Personal');
    const secondPair = {
      accessToken: fakeAccessToken({ ...claimsFor.Personal, jti: 'second' }),
      expiresAt: '2026-12-12T12:30:00+00:00',
      refreshToken: 'pahittad-tredje-refresh-token',
    };
    const pairs = [renewedPair, secondPair];
    let issued = 0;
    let validToken: string | null = null;
    const fetchMock = vi.fn(async (url: string, init: RequestInit) => {
      if (url.endsWith('/api/auth/refresh')) {
        const pair = pairs[issued++];
        validToken = pair.accessToken;
        return jsonResponse(200, pair);
      }
      return new Headers(init.headers).get('Authorization') === `Bearer ${validToken}`
        ? jsonResponse(201, { id: '1' })
        : jsonResponse(401, { status: 401 }, 'application/problem+json');
    });
    vi.stubGlobal('fetch', fetchMock);

    await apiFetch('/api/problems', { method: 'POST', body: problem });
    validToken = null; // The renewed token has expired too.
    await apiFetch('/api/problems', { method: 'POST', body: problem });

    const refreshBodies = (fetchMock.mock.calls as FetchCall[])
      .filter(([url]) => url.endsWith('/api/auth/refresh'))
      .map(([, init]) => init.body);
    expect(refreshBodies).toEqual([
      JSON.stringify({ refreshToken: testRefreshToken }),
      JSON.stringify({ refreshToken: renewedPair.refreshToken }),
    ]);
    expect(getSession()?.accessToken).toBe(secondPair.accessToken);
  });

  it('gör inte om ett sent 401 med nästa användares token när en annan har loggat in under tiden', async () => {
    signInAs('Personal');
    let releaseLate: () => void = () => undefined;
    const lateMayAnswer = new Promise<void>((resolve) => (releaseLate = resolve));
    const api = fakeApi(() => jsonResponse(200, renewedPair), { '/api/overview': lateMayAnswer });

    const late = failureOf(apiFetch('/api/overview'));
    await vi.waitFor(() => expect(api.callsTo('/api/overview')).toHaveLength(1));
    endSession();
    signInAs('Skiftledare');
    releaseLate();
    const error = await late;

    expect(error.status).toBe(401);
    expect(api.callsTo('/api/overview')).toHaveLength(1);
    expect(api.callsTo('/api/auth/refresh')).toHaveLength(0);
    expect(getSession()?.accessToken).toBe(tokenFor('Skiftledare'));
  });

  it.each([403, 500])('lämnar sessionen orörd när det omgjorda anropet får %i', async (status) => {
    signInAs('Personal');
    const api = fakeApi(() => jsonResponse(200, renewedPair), {}, status);

    const error = await failureOf(apiFetch('/api/problems', { method: 'POST', body: problem }));

    expect(error.status).toBe(status);
    expect(getSession()?.accessToken).toBe(renewedPair.accessToken);
    expect(api.callsTo('/api/problems')).toHaveLength(2);
    expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
  });

  it('ger båda anropen 401 och ett enda refresh-anrop när en delad förnyelse misslyckas', async () => {
    signInAs('Personal');
    let releaseRefresh: () => void = () => undefined;
    const refreshMayAnswer = new Promise<void>((resolve) => (releaseRefresh = resolve));
    const api = fakeApi(async () => {
      await refreshMayAnswer;
      return jsonResponse(401, { status: 401 }, 'application/problem+json');
    });

    const first = failureOf(apiFetch('/api/problems', { method: 'POST', body: problem }));
    const second = failureOf(apiFetch('/api/overview'));
    await vi.waitFor(() => {
      expect(api.callsTo('/api/problems')).toHaveLength(1);
      expect(api.callsTo('/api/overview')).toHaveLength(1);
      expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    });
    releaseRefresh();
    const errors = await Promise.all([first, second]);

    expect(errors.map((error) => error.status)).toEqual([401, 401]);
    expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    expect(api.callsTo('/api/problems')).toHaveLength(1);
    expect(api.callsTo('/api/overview')).toHaveLength(1);
    expect(getSession()).toBeNull();
  });

  describe.each([
    ['401 från förnyelsen', () => jsonResponse(401, { status: 401 }, 'application/problem+json')],
    ['429 från förnyelsen', () => jsonResponse(429, { status: 429 }, 'application/problem+json')],
    ['nätverksfel i förnyelsen', () => Promise.reject(new TypeError('Failed to fetch'))],
  ])('när förnyelsen misslyckas: %s', (_name, refreshAnswer) => {
    it('tömmer sessionen så att användaren hamnar i inloggningen, och ger anroparen 401', async () => {
      signInAs('Personal');
      const api = fakeApi(refreshAnswer);

      const error = await failureOf(apiFetch('/api/problems', { method: 'POST', body: problem }));

      expect(error.status).toBe(401);
      expect(getSession()).toBeNull();
      expect(api.callsTo('/api/problems')).toHaveLength(1);
      expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
    });
  });

  it('tömmer sessionen när det omgjorda anropet också får 401, och gör inte om det en gång till', async () => {
    signInAs('Personal');
    const api = fakeApi(() =>
      jsonResponse(200, {
        ...renewedPair,
        accessToken: fakeAccessToken({ ...claimsFor.Personal }),
      }),
    );

    const error = await failureOf(apiFetch('/api/problems', { method: 'POST', body: problem }));

    expect(error.status).toBe(401);
    expect(getSession()).toBeNull();
    expect(api.callsTo('/api/problems')).toHaveLength(2);
    expect(api.callsTo('/api/auth/refresh')).toHaveLength(1);
  });

  it('återupplivar inte sessionen när användaren hunnit logga ut under förnyelsen', async () => {
    signInAs('Personal');
    fakeApi(() => {
      endSession();
      return jsonResponse(200, renewedPair);
    });

    await failureOf(apiFetch('/api/problems', { method: 'POST', body: problem }));

    expect(getSession()).toBeNull();
  });

  it.each([
    ['inloggningen', '/api/auth/login', { email: 'a@example.test', password: 'fel' }],
    ['förnyelsen', '/api/auth/refresh', { refreshToken: 'gammal' }],
    ['utloggningen', '/api/auth/logout', { refreshToken: 'gammal' }],
  ])(
    'förnyar aldrig %s, och ett 401 därifrån avslutar inte sessionen',
    async (_name, path, body) => {
      signInAs('Personal');
      const api = fakeApi(() => jsonResponse(401, { status: 401 }, 'application/problem+json'));

      const error = await failureOf(apiFetch(path, { method: 'POST', body }));

      expect(error.status).toBe(401);
      expect(api.fetchMock).toHaveBeenCalledTimes(1);
      expect(authorizationOf(api.fetchMock.mock.calls[0] as FetchCall)).toBeNull();
      expect(getSession()).not.toBeNull();
    },
  );

  it('sparar varken token i localStorage, sessionStorage eller en cookie', async () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    signInAs('Personal');
    fakeApi(() => jsonResponse(200, renewedPair));

    await apiFetch('/api/problems', { method: 'POST', body: problem });

    expect(getSession()?.accessToken).toBe(renewedPair.accessToken);
    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(document.cookie).toBe('');
  });
});
