import { useQuery } from '@tanstack/react-query';
import { apiFetch } from '../lib/apiClient';

// UnitDto in the API: a ship or a terminal.
export interface Unit {
  id: number;
  name: string;
}

// The cache is emptied when the session ends (lib/queryClient.ts).
export const shipsKey = ['ships'] as const;

// GET /api/ships, for the route manager's choice of ship.
export function useShips() {
  return useQuery({
    queryKey: shipsKey,
    queryFn: ({ signal }) => apiFetch<Unit[]>('/api/ships', { signal }),
  });
}
