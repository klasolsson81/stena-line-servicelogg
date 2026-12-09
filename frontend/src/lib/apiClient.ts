import { expireSession, getSession } from '../auth/session';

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

// An empty body, for example 204, gives null: TanStack Query does not accept undefined as data.
// A caller that can get an empty answer types it as T | null.
export async function apiFetch<T>(path: string, options: ApiFetchOptions = {}): Promise<T> {
  const { method = 'GET', body, signal, timeoutMs = DEFAULT_TIMEOUT_MS } = options;
  const url = apiUrl(path);
  const accessToken = getSession()?.accessToken;
  const timeout = AbortSignal.timeout(timeoutMs);

  let response: Response;
  let text: string;
  try {
    response = await fetch(url, {
      method,
      headers: createHeaders(body !== undefined, accessToken),
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
    });
    text = await response.text();
  } catch (error) {
    // The caller cancelled, for example TanStack Query when the view closes. That is not an error to show.
    if (signal?.aborted) throw error;
    throw new ApiError(timeout.aborted ? 'timeout' : 'network');
  }

  if (!response.ok) {
    // A 401 to a call with the token means that the token has expired or is no longer valid. The
    // login call has no token, so a failed login does not end anything.
    if (response.status === 401 && accessToken) expireSession();
    throw new ApiError('http', response.status, fieldErrorsFrom(parseJson(text)));
  }
  return parseJson(text) as T;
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
