import { useQuery } from '@tanstack/react-query';
import type { UnitType } from '../auth/session';
import type { Loadable } from '../components/QueryState';
import { apiFetch } from '../lib/apiClient';

// UnitDto in the API: a ship or a terminal on the route.
export interface RouteUnit {
  id: number;
  name: string;
}

// A ship or a terminal, as the route manager chooses it with shipId or terminalId (docs/06).
export interface UnitRef {
  type: UnitType;
  id: number;
}

const searchKeys = { Ship: 'shipId', Terminal: 'terminalId' } satisfies Record<UnitType, string>;

// Only the route manager may list them. The route's units do not change during a session.
export function useShips() {
  return useQuery({
    queryKey: ['ships'],
    queryFn: ({ signal }) => apiFetch<RouteUnit[]>('/api/ships', { signal }),
    staleTime: Infinity,
  });
}

export function useTerminals() {
  return useQuery({
    queryKey: ['terminals'],
    queryFn: ({ signal }) => apiFetch<RouteUnit[]>('/api/terminals', { signal }),
    staleTime: Infinity,
  });
}

export interface RouteUnits {
  ships: RouteUnit[];
  terminals: RouteUnit[];
}

// The ships and the terminals as one, so that an error is shown once and Försök igen fetches both.
export function useRouteUnits(): Loadable<RouteUnits> {
  const ships = useShips();
  const terminals = useTerminals();
  return {
    data:
      ships.data && terminals.data ? { ships: ships.data, terminals: terminals.data } : undefined,
    error: ships.error ?? terminals.error,
    refetch: () => Promise.all([ships.refetch(), terminals.refetch()]),
  };
}

// The unit in an address such as /?shipId=1. Null unless it names exactly one unit with a positive
// whole id, the same rule as the API's.
export function unitFromSearch(search: URLSearchParams): UnitRef | null {
  const named = (Object.keys(searchKeys) as UnitType[]).filter((type) =>
    search.has(searchKeys[type]),
  );
  if (named.length !== 1) return null;

  const [type] = named;
  const value = search.get(searchKeys[type]) ?? '';
  return /^[1-9]\d*$/.test(value) ? { type, id: Number(value) } : null;
}

// The query that names the unit to the API and in the address: ?shipId=1 or ?terminalId=2.
export function unitSearch(unit: UnitRef): string {
  return `?${searchKeys[unit.type]}=${unit.id}`;
}
