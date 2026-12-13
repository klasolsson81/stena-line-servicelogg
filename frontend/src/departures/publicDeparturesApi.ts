import { apiFetch } from '../lib/apiClient';
import type { PublicDeparture, PublicDepartureDetail } from './publicDeparture';

// The two open endpoints. They need no token and no booking number (AK-3.4.1).
export function fetchPublicDepartures(signal?: AbortSignal): Promise<PublicDeparture[]> {
  return apiFetch<PublicDeparture[]>('/api/public/departures', { signal });
}

// The id is sent as it is in the address. One that is not a whole number gives 400 and one that does not
// exist 404, and the page shows the same message for both (AK-3.4.3).
export function fetchPublicDeparture(
  id: string,
  signal?: AbortSignal,
): Promise<PublicDepartureDetail> {
  return apiFetch<PublicDepartureDetail>(`/api/public/departures/${encodeURIComponent(id)}`, {
    signal,
  });
}
