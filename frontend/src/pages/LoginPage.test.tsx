import { act, screen } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { getSession, type Role } from '../auth/session';
import { signInAs, tokenFor } from '../test/accounts';
import { jsonResponse, neverResponds } from '../test/http';
import { renderAt } from '../test/renderAt';

const credentials = { email: 'malin.lind@servicelogg.test', password: 'påhittat-lösenord-1' };

function respondWith(response: Response) {
  const fetchMock = vi.fn().mockResolvedValue(response);
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function tokenResponse(role: Role) {
  return jsonResponse(200, {
    accessToken: tokenFor(role),
    expiresAt: '2026-12-10T08:15:00Z',
    refreshToken: 'pahittad-refresh-token',
  });
}

async function logIn(user: UserEvent = userEvent.setup()) {
  await user.type(await screen.findByLabelText('E-post'), credentials.email);
  await user.type(screen.getByLabelText('Lösenord'), credentials.password);
  await user.click(screen.getByRole('button', { name: 'Logga in' }));
}

describe('LoginPage', () => {
  it('visar fält med etiketter och autocomplete för inloggning', async () => {
    renderAt('/login');

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(screen.getByLabelText('E-post')).toHaveAttribute('autocomplete', 'username');
    expect(screen.getByLabelText('Lösenord')).toHaveAttribute('autocomplete', 'current-password');
    expect(screen.getByLabelText('Lösenord')).toHaveAttribute('type', 'password');
  });

  it('visar ett fel som inte pekar ut e-post eller lösenord när inloggningen misslyckas', async () => {
    respondWith(jsonResponse(401, { status: 401 }, 'application/problem+json'));
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Fel e-post eller lösenord. Kontrollera uppgifterna och försök igen.',
    );
    expect(screen.getByLabelText('E-post')).not.toHaveAttribute('aria-invalid');
    expect(screen.getByLabelText('Lösenord')).not.toHaveAttribute('aria-invalid');
    expect(screen.getByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(getSession()).toBeNull();
  });

  it('skickar bara e-post och lösenord, utan token, roll eller enhet', async () => {
    const fetchMock = respondWith(tokenResponse('Personal'));
    renderAt('/login');

    await logIn();

    await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' });
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('http://localhost:5080/api/auth/login');
    expect(init.method).toBe('POST');
    expect(JSON.parse(init.body as string)).toEqual(credentials);
    expect(new Headers(init.headers).has('Authorization')).toBe(false);
  });

  it('lägger inte token i webbläsarens lagring eller i en cookie efter inloggningen', async () => {
    respondWith(tokenResponse('Skiftledare'));
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    renderAt('/login');

    await logIn();

    await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' });
    expect(getSession()?.accessToken).toBe(tokenFor('Skiftledare'));
    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(document.cookie).toBe('');
  });

  it.each([
    ['Personal', 'Översikt för enheten'],
    ['Skiftledare', 'Översikt för enheten'],
    ['Ruttansvarig', 'Topp fem återkommande per fartyg'],
  ] as const)('tar %s till startvyn %s efter inloggningen', async (role, startView) => {
    respondWith(tokenResponse(role));
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('heading', { level: 1, name: startView })).toBeInTheDocument();
  });

  it('skickar den som redan är inloggad till startvyn', async () => {
    signInAs('Ruttansvarig');

    renderAt('/login');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Topp fem återkommande per fartyg' }),
    ).toBeInTheDocument();
  });

  it('gör knappen inaktiv under anropet, så att formuläret inte skickas två gånger', async () => {
    const fetchMock = vi.fn(neverResponds);
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();
    renderAt('/login');

    await logIn(user);
    const button = screen.getByRole('button', { name: 'Loggar in …' });
    await user.click(button);
    await user.type(screen.getByLabelText('Lösenord'), '{Enter}');

    expect(button).toHaveAttribute('aria-disabled', 'true');
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('visar Servern startar … när svaret dröjer, som när API:t vaknar efter att ha sovit', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    renderAt('/login');

    await logIn(userEvent.setup({ advanceTimers: vi.advanceTimersByTime }));
    expect(screen.queryByText('Servern startar …')).not.toBeInTheDocument();
    act(() => vi.advanceTimersByTime(3_000));

    expect(screen.getByText('Servern startar …')).toBeInTheDocument();
  });

  it('väntar längre på inloggningen än på andra anrop och ger ett eget fel vid tidsgränsen', async () => {
    const timeout = vi
      .spyOn(AbortSignal, 'timeout')
      .mockImplementation(() => AbortSignal.abort(new DOMException('', 'TimeoutError')));
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Servern svarade inte i tid. Försök igen om en stund.',
    );
    expect(timeout).toHaveBeenCalledWith(60_000);
  });

  it('ger ett eget fel när servern inte går att nå', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Det gick inte att nå servern. Kontrollera anslutningen och försök igen.',
    );
  });

  it('MB-4.1: ber användaren vänta när servern har stoppat för många försök', async () => {
    respondWith(jsonResponse(429, { status: 429 }, 'application/problem+json'));
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'För många inloggningsförsök. Vänta en stund och försök sedan igen.',
    );
  });

  it('kräver e-post och lösenord innan något skickas', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();
    renderAt('/login');

    await user.click(await screen.findByRole('button', { name: 'Logga in' }));

    expect(screen.getByLabelText('E-post')).toHaveAccessibleDescription('Fyll i e-post.');
    expect(screen.getByLabelText('Lösenord')).toHaveAccessibleDescription('Fyll i lösenord.');
    expect(screen.getByLabelText('E-post')).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText('E-post')).toHaveFocus();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('visar valideringsfel från API:t vid fältet', async () => {
    respondWith(
      jsonResponse(
        400,
        { status: 400, errors: { Email: ['Ange en giltig e-postadress.'] } },
        'application/problem+json',
      ),
    );
    renderAt('/login');

    await logIn();

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(screen.getByLabelText('E-post')).toHaveAccessibleDescription(
      'Ange en giltig e-postadress.',
    );
  });
});
