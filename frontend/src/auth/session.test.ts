import { describe, expect, it, vi } from 'vitest';
import { claimsFor, fakeAccessToken, testRefreshToken, tokenFor } from '../test/accounts';
import { endSession, expireSession, getSession, startSession } from './session';

describe('session', () => {
  it('håller token i minnet och läser roll och enhet ur tokenens payload', () => {
    const token = tokenFor('Personal');

    startSession({ accessToken: token, refreshToken: testRefreshToken });

    expect(getSession()).toEqual({
      accessToken: token,
      refreshToken: testRefreshToken,
      role: 'Personal',
      unitType: 'Ship',
      unitId: claimsFor.Personal.unit_id,
    });
  });

  it('håller refresh token från inloggningen i minnet, tillsammans med access token', () => {
    startSession({ accessToken: tokenFor('Skiftledare'), refreshToken: testRefreshToken });

    expect(getSession()).toMatchObject({
      accessToken: tokenFor('Skiftledare'),
      refreshToken: testRefreshToken,
    });
  });

  it('läser unit_id som ett tal, så som API:t utfärdar det', () => {
    startSession(
      withRefreshToken(fakeAccessToken({ role: 'Skiftledare', unit_type: 'Terminal', unit_id: 3 })),
    );

    expect(getSession()).toMatchObject({ unitType: 'Terminal', unitId: 3 });
  });

  it('ger Ruttansvarig ingen enhet, eftersom tokenen saknar den', () => {
    startSession(withRefreshToken(tokenFor('Ruttansvarig')));

    expect(getSession()).toMatchObject({ role: 'Ruttansvarig', unitType: null, unitId: null });
  });

  it('lägger inte tokenerna i localStorage, sessionStorage eller en cookie', () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem');

    startSession(withRefreshToken(tokenFor('Skiftledare')));

    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(document.cookie).toBe('');
  });

  it('avvisar en token utan någon av appens roller', () => {
    expect(() => startSession(withRefreshToken(fakeAccessToken({ role: 'Admin' })))).toThrow();
    expect(getSession()).toBeNull();
  });

  it.each([
    ['utloggningen', endSession],
    ['ett 401-svar', expireSession],
  ])('töms vid %s', (_reason, end) => {
    startSession(withRefreshToken(tokenFor('Personal')));

    end();

    expect(getSession()).toBeNull();
  });
});

function withRefreshToken(accessToken: string) {
  return { accessToken, refreshToken: testRefreshToken };
}
