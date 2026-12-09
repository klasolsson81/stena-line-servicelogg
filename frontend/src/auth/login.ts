import { apiFetch } from '../lib/apiClient';
import { endSession, getSession, startSession, type Session, type Tokens } from './session';

// Render Hobby puts the API to sleep after 15 minutes without calls, and waking it can take close to
// a minute. 90 seconds keeps the page's promise, up to a minute, with a margin. Other calls keep
// apiFetch's 15 seconds.
export const LOGIN_TIMEOUT_MS = 90_000;

export interface Credentials {
  email: string;
  password: string;
}

// The response also has expiresAt. Version 1.0 does not renew the access token: an expired one gives
// 401, apiFetch ends the session, and the user logs in again. The refresh token is only for Logga ut
// (docs/06-teknisk-plan.md, Refresh token och utloggning).
export async function logIn(credentials: Credentials): Promise<Session> {
  const tokens = await apiFetch<Tokens>('/api/auth/login', {
    method: 'POST',
    body: credentials,
    timeoutMs: LOGIN_TIMEOUT_MS,
  });
  return startSession(tokens);
}

// The session ends at once, also when the call fails, so the next person on a shared device starts
// signed out. The call then asks the API to revoke the refresh token's chain. It is sent without the
// access token, so its answer can never end a later session. An access token that has already left
// the device works for at most 15 more minutes.
export function logOut() {
  const refreshToken = getSession()?.refreshToken;
  endSession();
  if (!refreshToken) return;
  apiFetch('/api/auth/logout', { method: 'POST', body: { refreshToken } }).catch(() => undefined);
}
