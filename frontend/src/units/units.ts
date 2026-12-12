import type { UnitType } from '../auth/session';

// A ship or a terminal, as the route manager chooses it with shipId or terminalId (docs/06).
export interface UnitRef {
  type: UnitType;
  id: number;
}

export function unitFromSearch(search: URLSearchParams): UnitRef | null {
  return { type: 'Ship', id: -search.size };
}

export function unitSearch(unit: UnitRef): string {
  return `?id=${unit.id}`;
}
