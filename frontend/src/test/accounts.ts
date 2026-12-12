import { startSession, type Role } from '../auth/session';

// The claims in the API's token (docs/06-teknisk-plan.md, Vilken data varje roll ser). unit_id is the
// ship's or terminal's id, a number in the payload. The client never checks the signature, so the
// test tokens have a made-up one.
export const claimsFor: Record<Role, Record<string, string | number>> = {
  Personal: {
    sub: '5d0f4a52-2b1e-4c1a-9a57-1f0f3c6b8e01',
    role: 'Personal',
    unit_type: 'Ship',
    unit_id: 1,
  },
  Skiftledare: {
    sub: '9a3b7c21-4d5e-4f60-8a71-b2c3d4e5f607',
    role: 'Skiftledare',
    unit_type: 'Terminal',
    unit_id: 2,
  },
  Ruttansvarig: { sub: 'e4d3c2b1-a0f9-4e8d-9c7b-6a5f4e3d2c1b', role: 'Ruttansvarig' },
};

// The shift leader in claimsFor works in a terminal. Passenger messages belong to a departure, so only a
// shift leader on a ship writes them (KF-7, KF-13).
export const shipShiftLeaderClaims = { ...claimsFor.Skiftledare, unit_type: 'Ship', unit_id: 1 };

export const testRefreshToken = 'pahittad-refresh-token';

export function fakeAccessToken(claims: object): string {
  return [{ alg: 'HS256', typ: 'JWT' }, claims].map(base64Url).join('.') + '.c2lnbmF0dXI';
}

export function tokenFor(role: Role): string {
  return fakeAccessToken(claimsFor[role]);
}

export function signInAs(role: Role) {
  startSession({ accessToken: tokenFor(role), refreshToken: testRefreshToken });
}

export function signInAsShipShiftLeader() {
  startSession({
    accessToken: fakeAccessToken(shipShiftLeaderClaims),
    refreshToken: testRefreshToken,
  });
}

function base64Url(value: object): string {
  return btoa(JSON.stringify(value)).replace(/=+$/, '').replaceAll('+', '-').replaceAll('/', '_');
}
