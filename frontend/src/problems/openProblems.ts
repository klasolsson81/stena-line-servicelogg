import { useQuery } from '@tanstack/react-query';
import type { UnitType } from '../auth/session';
import { apiFetch } from '../lib/apiClient';
import { unitSearch, type UnitRef } from '../units/units';
import type { DepartureRef, Problem } from './problem';

// UnitProblemsDto in the API: the open problems in the order the API sorts them, High first and the
// oldest first within the same severity (AK-1.2.1). currentDeparture is null in a terminal.
export interface UnitProblems {
  unitType: UnitType;
  unitId: number;
  unitName: string;
  currentDeparture: DepartureRef | null;
  problems: Problem[];
}

// Under the key of the problems, so that a change to the problems can refresh every list at once.
export const openProblemsKey = ['problems', 'open'] as const;

// Without a unit the API answers with the unit in the token. Only the route manager names one.
export function useOpenProblems(unit?: UnitRef, enabled = true) {
  const search = unit ? unitSearch(unit) : '';
  return useQuery({
    queryKey: [...openProblemsKey, search],
    queryFn: ({ signal }) => apiFetch<UnitProblems>(`/api/problems${search}`, { signal }),
    enabled,
  });
}
