import { act, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { getSession, type Role } from './auth/session';
import { apiFetch } from './lib/apiClient';
import { signInAs, testRefreshToken } from './test/accounts';
import { jsonResponse, neverResponds } from './test/http';
import { renderAt } from './test/renderAt';

const problemId = '3f2b8c1e-6a4d-4f5e-9b7a-2c1d0e9f8a7b';

const internalPaths = [
  '/',
  '/problems/new',
  `/problems/${problemId}`,
  `/problems/${problemId}/close`,
  '/handover-notes/new',
  '/recurring-problems',
  '/archive',
];

// The overview fetches its list (US-1.2), so the tests of Logga ut look only at the call to logout.
function isLogout(url: string) {
  return url.endsWith('/api/auth/logout');
}

function logoutCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return fetchMock.mock.calls.filter(([url]) => isLogout(url as string));
}

describe('routes', () => {
  it.each([
    ['/', 'Översikt för enheten', 'Personal'],
    ['/problems/new', 'Logga problem', 'Personal'],
    [`/problems/${problemId}`, 'Problemdetalj och redigera', 'Personal'],
    [`/problems/${problemId}/close`, 'Stäng problem', 'Skiftledare'],
    ['/handover-notes/new', 'Skriv överlämningsanteckning', 'Skiftledare'],
    ['/recurring-problems', 'Topp fem återkommande per fartyg', 'Ruttansvarig'],
    ['/archive', 'Arkiv och sök', 'Ruttansvarig'],
  ] as const)('visar %s som vyn %s för %s i den gemensamma layouten', async (path, view, role) => {
    signInAs(role);

    renderAt(path);

    expect(await screen.findByRole('heading', { level: 1, name: view })).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Huvudmeny' })).toBeInTheDocument();
  });

  it('visar inloggningen utan huvudmenyn', async () => {
    renderAt('/login');

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(screen.queryByRole('navigation', { name: 'Huvudmeny' })).not.toBeInTheDocument();
  });

  it('visar 404-sidan i den gemensamma layouten för en okänd adress', async () => {
    signInAs('Personal');

    renderAt('/finns-inte');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Sidan finns inte' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Huvudmeny' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till översikten' })).toHaveAttribute('href', '/');
  });
});

describe('inloggningen i routerna', () => {
  it.each([...internalPaths, '/finns-inte'])(
    'AK-3.4.4: skickar den som inte är inloggad från %s till inloggningen',
    async (path) => {
      const router = renderAt(path);

      expect(
        await screen.findByRole('heading', { level: 1, name: 'Logga in' }),
      ).toBeInTheDocument();
      expect(router.state.location.pathname).toBe('/login');
    },
  );

  it('tömmer sessionen och visar inloggningen när ett annat anrop än inloggningen får 401', async () => {
    signInAs('Personal');
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(jsonResponse(401, { status: 401 }, 'application/problem+json')),
    );
    renderAt('/');
    await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' });

    await act(() => apiFetch('/api/problems').catch(() => undefined));

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Du har loggats ut. Logga in igen.');
    expect(screen.getByRole('status')).toHaveFocus();
    expect(getSession()).toBeNull();
  });

  it('loggar ut, tömmer sessionen och visar inloggningen med fokus på rubriken', async () => {
    signInAs('Skiftledare');
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('button', { name: 'Logga ut' }));

    const heading = await screen.findByRole('heading', { level: 1, name: 'Logga in' });
    expect(heading).toHaveFocus();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(getSession()).toBeNull();
  });

  it('skickar refresh token till logout vid Logga ut, så att API:t återkallar kedjan', async () => {
    signInAs('Personal');
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('button', { name: 'Logga ut' }));

    await screen.findByRole('heading', { level: 1, name: 'Logga in' });
    expect(logoutCalls(fetchMock)).toHaveLength(1);
    const [url, init] = logoutCalls(fetchMock)[0] as [string, RequestInit];
    expect(url).toBe('http://localhost:5080/api/auth/logout');
    expect(init.method).toBe('POST');
    expect(JSON.parse(init.body as string)).toEqual({ refreshToken: testRefreshToken });
    expect(new Headers(init.headers).has('Authorization')).toBe(false);
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(document.cookie).toBe('');
  });

  it('visar inte Du har loggats ut när logout svarar 401, eftersom anropet saknar access token', async () => {
    signInAs('Personal');
    const fetchMock = vi.fn((url: string, init: RequestInit) =>
      isLogout(url) ? Promise.resolve(unauthorized()) : neverResponds(url, init),
    );
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('button', { name: 'Logga ut' }));
    await settle();

    expect(screen.getByRole('heading', { level: 1, name: 'Logga in' })).toHaveFocus();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(logoutCalls(fetchMock)).toHaveLength(1);
    expect(getSession()).toBeNull();
  });

  it('låter ett sent 401 från logout vara när nästa användare redan har loggat in', async () => {
    signInAs('Personal');
    let respond: (response: Response) => void = () => undefined;
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string, init: RequestInit) =>
        isLogout(url)
          ? new Promise<Response>((resolve) => (respond = resolve))
          : neverResponds(url, init),
      ),
    );
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('button', { name: 'Logga ut' }));
    await screen.findByRole('heading', { level: 1, name: 'Logga in' });
    act(() => signInAs('Skiftledare'));
    await act(async () => respond(unauthorized()));
    await settle();

    expect(getSession()).toMatchObject({ role: 'Skiftledare' });
    expect(
      screen.getByRole('heading', { level: 1, name: 'Översikt för enheten' }),
    ).toBeInTheDocument();
  });

  it('loggar ut också när logout-anropet misslyckas', async () => {
    signInAs('Personal');
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('button', { name: 'Logga ut' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(getSession()).toBeNull();
  });
});

describe('det varje roll får se (#33)', () => {
  it.each([
    ['Personal', ['Översikt']],
    ['Skiftledare', ['Översikt']],
    ['Ruttansvarig', ['Översikt', 'Topp fem', 'Arkiv']],
  ] as const)('visar bara de vyer i huvudmenyn som %s får se', async (role, links) => {
    signInAs(role);

    renderAt('/');

    const menu = await screen.findByRole('navigation', { name: 'Huvudmeny' });
    expect(
      within(menu)
        .getAllByRole('link')
        .map((link) => link.textContent),
    ).toEqual(links);
  });

  it.each([
    ['Personal', true],
    ['Skiftledare', true],
    ['Ruttansvarig', false],
  ] as const)('AK-1.1.6: %s ser Logga problem i översikten: %s', async (role, shown) => {
    signInAs(role);

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' });
    expect(screen.queryByRole('link', { name: 'Logga problem' }) !== null).toBe(shown);
  });

  it('AK-1.1.6: visar Ingen behörighet när Ruttansvarig öppnar Logga problem', async () => {
    signInAs('Ruttansvarig');

    renderAt('/problems/new');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Ingen behörighet' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till startvyn' })).toHaveAttribute(
      'href',
      '/recurring-problems',
    );
  });

  it.each([
    ['Personal', `/problems/${problemId}/close`, '/'],
    ['Ruttansvarig', `/problems/${problemId}/close`, '/recurring-problems'],
    ['Personal', '/handover-notes/new', '/'],
    ['Ruttansvarig', '/handover-notes/new', '/recurring-problems'],
    ['Personal', '/recurring-problems', '/'],
    ['Skiftledare', '/recurring-problems', '/'],
    ['Personal', '/archive', '/'],
    ['Skiftledare', '/archive', '/'],
  ] satisfies [Role, string, string][])(
    'visar Ingen behörighet när %s öppnar %s, med en länk till startvyn %s',
    async (role, path, startPath) => {
      signInAs(role);

      renderAt(path);

      expect(
        await screen.findByRole('heading', { level: 1, name: 'Ingen behörighet' }),
      ).toBeInTheDocument();
      expect(screen.getByRole('link', { name: 'Till startvyn' })).toHaveAttribute(
        'href',
        startPath,
      );
    },
  );
});

function unauthorized() {
  return jsonResponse(401, { status: 401 }, 'application/problem+json');
}

// Lets a call that the test does not wait for, such as logout, get its answer and finish.
async function settle() {
  await act(() => new Promise((resolve) => setTimeout(resolve, 20)));
}
