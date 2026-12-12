import {
  expireSession,
  getSession,
  getSessionGeneration,
  renewTokens,
  type Tokens,
} from '../auth/session';

export type FieldErrors = Record<string, string[]>;

type ApiErrorKind = 'network' | 'timeout' | 'http';

// The part of ProblemDetails (RFC 9457) that the client reads. The other fields are never shown.
interface ProblemDetails {
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly kind: ApiErrorKind;
  readonly status: number | null;
  readonly fieldErrors: FieldErrors;

  constructor(kind: ApiErrorKind, status: number | null = null, fieldErrors: FieldErrors = {}) {
    super(messageFor(kind, status));
    this.name = 'ApiError';
    this.kind = kind;
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

export interface ApiFetchOptions {
  method?: 'GET' | 'POST' | 'PUT';
  body?: unknown;
  signal?: AbortSignal;
  timeoutMs?: number;
}

const DEFAULT_TIMEOUT_MS = 15_000;

// Also used by the views' own texts, which add what the user can do.
export const apiErrorTitles = {
  timeout: 'Servern svarade inte i tid.',
  network: 'Det gick inte att nå servern.',
  invalidFields: 'Kontrollera de markerade fälten.',
};

export const MISSING_API_URL = 'VITE_API_URL saknas. Kopiera frontend/.env.example till .env.';

// Login, refresh and logout are open: they carry no access token, are never renewed and never end a
// session. A 401 from them means wrong credentials or a refresh token that is no longer valid.
const AUTH_PATH_PREFIX = '/api/auth/';
const REFRESH_PATH = '/api/auth/refresh';

interface Reply {
  status: number;
  ok: boolean;
  text: string;
}

// An empty body, for example 204, gives null: TanStack Query does not accept undefined as data.
// A caller that can get an empty answer types it as T | null.
export async function apiFetch<T>(path: string, options: ApiFetchOptions = {}): Promise<T> {
  const url = apiUrl(path);
  const accessToken = path.startsWith(AUTH_PATH_PREFIX) ? undefined : getSession()?.accessToken;

  const generation = getSessionGeneration();

  let reply = await send(url, options, accessToken);
  // A 401 to a call with the token means that the token has expired or is no longer valid.
  if (reply.status === 401 && accessToken) {
    reply = await repeatAfterRenewal(url, options, { accessToken, generation }, reply);
  }

  if (!reply.ok) throw new ApiError('http', reply.status, fieldErrorsFrom(parseJson(reply.text)));
  return parseJson(reply.text) as T;
}

async function send(
  url: string,
  { method = 'GET', body, signal, timeoutMs = DEFAULT_TIMEOUT_MS }: ApiFetchOptions,
  accessToken: string | undefined,
): Promise<Reply> {
  const timeout = AbortSignal.timeout(timeoutMs);
  try {
    const response = await fetch(url, {
      method,
      headers: createHeaders(body !== undefined, accessToken),
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
    });
    return { status: response.status, ok: response.ok, text: await response.text() };
  } catch (error) {
    // The caller cancelled, for example TanStack Query when the view closes. That is not an error to show.
    if (signal?.aborted) throw error;
    throw new ApiError(timeout.aborted ? 'timeout' : 'network');
  }
}

interface SentWith {
  accessToken: string;
  generation: number;
}

// The call is repeated once, with the same body, and then its answer counts: a second 401 ends the session.
// When the renewal fails, the original 401 stands and the session has been ended.
// If the session that sent the call has ended, for example the user logged out and someone else logged in
// while the call was on its way, the 401 stands and the other session is left alone: the call is never
// repeated with another user's token.
async function repeatAfterRenewal(
  url: string,
  options: ApiFetchOptions,
  sentWith: SentWith,
  unauthorized: Reply,
): Promise<Reply> {
  const sameSession = () => getSessionGeneration() === sentWith.generation;
  // The session has already ended when the 401 arrives: do not renew for someone else's session.
  if (!sameSession()) return unauthorized;

  // Another call may have renewed the pair while this call's answer was on its way.
  const alreadyRenewed = getSession()?.accessToken !== sentWith.accessToken;
  if (!alreadyRenewed && !(await renewSession())) return unauthorized;

  // Defence in depth: the session can also be replaced while the renewal runs or is awaited. Then the token
  // in the session belongs to someone else, and the call is not repeated with it.
  const renewedToken = getSession()?.accessToken;
  if (!renewedToken || !sameSession()) return unauthorized;

  const repeated = await send(url, options, renewedToken);
  if (repeated.status === 401 && getSession()?.accessToken === renewedToken) expireSession();
  return repeated;
}

// Calls that get a 401 at the same time share one renewal. A refresh token works once, so two renewals
// with the same token look like a reuse, and the API then revokes the whole chain (docs/06-teknisk-plan.md).
let renewal: Promise<boolean> | null = null;

function renewSession(): Promise<boolean> {
  renewal ??= requestNewTokens().finally(() => {
    renewal = null;
  });
  return renewal;
}

// Any failure ends the session: a refusal, 429, no answer, or a pair the client cannot read. The new
// pair only goes to the session in memory. If the user logged out meanwhile, it is dropped.
async function requestNewTokens(): Promise<boolean> {
  const refreshToken = getSession()?.refreshToken;
  if (!refreshToken) return false;

  const generation = getSessionGeneration();
  const stillSignedIn = () => getSessionGeneration() === generation;
  let renewed = false;
  try {
    const reply = await send(
      apiUrl(REFRESH_PATH),
      { method: 'POST', body: { refreshToken } },
      undefined,
    );
    if (reply.ok && stillSignedIn()) {
      renewTokens(parseJson(reply.text) as Tokens);
      renewed = true;
    }
  } catch {
    // The same as a refusal.
  }
  if (!renewed && stillSignedIn()) expireSession();
  return renewed;
}

function apiUrl(path: string): string {
  const baseUrl = import.meta.env.VITE_API_URL;
  if (!baseUrl) throw new Error(MISSING_API_URL);
  return `${baseUrl.replace(/\/$/, '')}${path}`;
}

function createHeaders(hasBody: boolean, accessToken: string | undefined): Record<string, string> {
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (hasBody) headers['Content-Type'] = 'application/json';
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  return headers;
}

function parseJson(text: string): unknown {
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

function fieldErrorsFrom(body: unknown): FieldErrors {
  const errors = (body as ProblemDetails | null)?.errors;
  if (!errors) return {};
  return Object.fromEntries(
    Object.entries(errors).map(([key, messages]) => [toFieldName(key), messages]),
  );
}

// ASP.NET Core names a field after the C# property ("Location") or the JSON path ("$.location").
function toFieldName(key: string): string {
  const name = key.replace(/^\$\./, '');
  return name.charAt(0).toLowerCase() + name.slice(1);
}

function messageFor(kind: ApiErrorKind, status: number | null): string {
  if (kind === 'timeout') return apiErrorTitles.timeout;
  if (kind === 'network') return apiErrorTitles.network;
  switch (status) {
    case 400:
      return apiErrorTitles.invalidFields;
    case 401:
      return 'Logga in igen.';
    case 403:
      return 'Du har inte behörighet till det här.';
    case 404:
      return 'Det du söker finns inte.';
    case 409:
      return 'Det går inte just nu. Ladda om sidan och försök igen.';
    case 429:
      return 'För många försök. Vänta en stund och försök igen.';
    default:
      return 'Något gick fel på servern.';
  }
}
