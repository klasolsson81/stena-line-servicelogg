import { apiFetch } from '../lib/apiClient';
import { startSession, type Session } from './session';

// Render Hobby puts the API to sleep after 15 minutes without calls, and waking it can take close to
// a minute. Other calls keep apiFetch's 15 seconds.
export const LOGIN_TIMEOUT_MS = 60_000;

export interface Credentials {
  email: string;
  password: string;
}

// The response also has expiresAt and refreshToken. Version 1.0 uses neither and does not keep the
// refresh token: an expired access token gives 401, apiFetch ends the session, and the user logs in
// again (docs/06-teknisk-plan.md, Refresh token och utloggning).
interface TokenResponse {
  accessToken: string;
}

export async function logIn(credentials: Credentials): Promise<Session> {
  const { accessToken } = await apiFetch<TokenResponse>('/api/auth/login', {
    method: 'POST',
    body: credentials,
    timeoutMs: LOGIN_TIMEOUT_MS,
  });
  return startSession(accessToken);
}
