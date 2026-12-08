import { startSession, type Role } from '../auth/session';

// The claims in the API's token (docs/06-teknisk-plan.md, Vilken data varje roll ser). The client
// never checks the signature, so the test tokens have a made-up one.
export const claimsFor: Record<Role, Record<string, string>> = {
  Personal: {
    sub: '5d0f4a52-2b1e-4c1a-9a57-1f0f3c6b8e01',
    role: 'Personal',
    unit_type: 'Ship',
    unit_id: '2c7e9d1a-6f3b-4e8a-b2d4-7a9c0e1f3b55',
  },
  Skiftledare: {
    sub: '9a3b7c21-4d5e-4f60-8a71-b2c3d4e5f607',
    role: 'Skiftledare',
    unit_type: 'Terminal',
    unit_id: '7f1e2d3c-4b5a-4968-8776-a5b4c3d2e1f0',
  },
  Ruttansvarig: { sub: 'e4d3c2b1-a0f9-4e8d-9c7b-6a5f4e3d2c1b', role: 'Ruttansvarig' },
};

export function fakeAccessToken(claims: object): string {
  return [{ alg: 'HS256', typ: 'JWT' }, claims].map(base64Url).join('.') + '.c2lnbmF0dXI';
}

export function tokenFor(role: Role): string {
  return fakeAccessToken(claimsFor[role]);
}

export function signInAs(role: Role) {
  startSession(tokenFor(role));
}

function base64Url(value: object): string {
  return btoa(JSON.stringify(value)).replace(/=+$/, '').replaceAll('+', '-').replaceAll('/', '_');
}
