import { apiFetch } from '../lib/apiClient';
import { startSession, type Session } from './session';

// Render Hobby puts the API to sleep after 15 minutes without calls, and waking it can take close to
// a minute. Other calls keep apiFetch's 15 seconds.
export const LOGIN_TIMEOUT_MS = 60_000;

export interface Credentials {
  email: string;
  password: string;
}

// The response also has expiresAt. The client does not use it: an expired token gives 401, and
// apiFetch then ends the session.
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
