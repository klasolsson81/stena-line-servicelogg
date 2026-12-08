import { describe, expect, it } from 'vitest';
import { endSession, expireSession } from '../auth/session';
import { signInAs } from '../test/accounts';
import { createQueryClient } from './queryClient';

describe('createQueryClient', () => {
  it.each([
    ['användaren loggar ut', endSession],
    ['ett anrop får 401', expireSession],
  ])('tömmer cachen när %s, så att nästa användare inte ser den förras data', (_when, end) => {
    const queryClient = createQueryClient();
    signInAs('Personal');
    queryClient.setQueryData(['problems'], [{ id: '1' }]);

    end();

    expect(queryClient.getQueryData(['problems'])).toBeUndefined();
  });
});
