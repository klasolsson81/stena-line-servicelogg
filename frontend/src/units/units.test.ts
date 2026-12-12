import { describe, expect, it } from 'vitest';
import { unitFromSearch, unitSearch } from './units';

describe('enheten i adressen', () => {
  it.each([
    ['shipId=1', { type: 'Ship', id: 1 }],
    ['terminalId=2', { type: 'Terminal', id: 2 }],
  ])('AK-1.2.2: läser %s som den valda enheten', (search, unit) => {
    expect(unitFromSearch(new URLSearchParams(search))).toEqual(unit);
  });

  it.each(['', 'shipId=1&terminalId=2', 'shipId=abc', 'shipId=1.5', 'shipId=0', 'terminalId=-2'])(
    'väljer ingen enhet för "%s", som API:t skulle neka',
    (search) => {
      expect(unitFromSearch(new URLSearchParams(search))).toBeNull();
    },
  );

  it('skriver enheten som query till API:t', () => {
    expect(unitSearch({ type: 'Ship', id: 1 })).toBe('?shipId=1');
    expect(unitSearch({ type: 'Terminal', id: 2 })).toBe('?terminalId=2');
  });
});
