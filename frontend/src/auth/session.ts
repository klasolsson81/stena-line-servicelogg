import { useSyncExternalStore } from 'react';

export type Role = 'Personal' | 'Skiftledare' | 'Ruttansvarig';
export type UnitType = 'Ship' | 'Terminal';

export interface Tokens {
  accessToken: string;
  refreshToken: string;
}

export interface Session extends Tokens {
  role: Role;
  unitType: UnitType | null;
  unitId: number | null;
}

const roles: readonly Role[] = ['Personal', 'Skiftledare', 'Ruttansvarig'];
const unitTypes: readonly UnitType[] = ['Ship', 'Terminal'];

// Both tokens only in memory, never in localStorage, sessionStorage or a cookie, so reloading the page
// signs the user out. The reasons are in docs/06-teknisk-plan.md (Tokenlagringen).
let session: Session | null = null;
let expired = false;
// Counts the sessions, not the renewals: login, logout and expiry start a new one, a renewal keeps it. A call
// that is answered after its session has ended can see that the session it was sent for is gone.
let generation = 0;
const listeners = new Set<() => void>();

export function getSession(): Session | null {
  return session;
}

// Role and unit are read from the payload without checking the signature. They only decide what the
// interface shows. The API checks the signature and decides on every call.
export function startSession(tokens: Tokens): Session {
  const started = sessionFrom(tokens);
  update(started, false);
  return started;
}

// The API has issued a new pair for the same session. It is the same session: the generation stays.
export function renewTokens(tokens: Tokens): Session {
  const renewed = sessionFrom(tokens);
  session = renewed;
  expired = false;
  listeners.forEach((listener) => listener());
  return renewed;
}

export function getSessionGeneration(): number {
  return generation;
}

function sessionFrom({ accessToken, refreshToken }: Tokens): Session {
  const claims = readClaims(accessToken);
  const role = roles.find((r) => r === claims.role);
  if (!role) throw new Error('Tokenen har ingen av appens roller.');

  return {
    accessToken,
    refreshToken,
    role,
    unitType: unitTypes.find((t) => t === claims.unit_type) ?? null,
    unitId: typeof claims.unit_id === 'number' ? claims.unit_id : null,
  };
}

// The user logs out.
export function endSession() {
  update(null, false);
}

// The API answered 401 to a call with the token: it has expired or is no longer valid.
export function expireSession() {
  update(null, true);
}

export function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function useSession(): Session | null {
  return useSyncExternalStore(subscribe, getSession);
}

export function useSessionExpired(): boolean {
  return useSyncExternalStore(subscribe, () => expired);
}

// For views behind RequireSession, which never renders them without a session.
export function useSignedInSession(): Session {
  const current = useSession();
  if (!current) throw new Error('useSignedInSession används bara bakom RequireSession.');
  return current;
}

function update(next: Session | null, nextExpired: boolean) {
  generation++;
  session = next;
  expired = nextExpired;
  listeners.forEach((listener) => listener());
}

function readClaims(accessToken: string): Record<string, unknown> {
  const payload = accessToken.split('.')[1] ?? '';
  const base64 = payload.replaceAll('-', '+').replaceAll('_', '/');
  const bytes = Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
  return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
}
