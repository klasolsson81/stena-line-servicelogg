import { apiFetch } from '../lib/apiClient';
import type { PassengerMessage, ShipDeparture } from './passengerMessage';

// The ship's departures for the shift leader. The API reads the ship from the token.
export function fetchShipDepartures(signal?: AbortSignal): Promise<ShipDeparture[]> {
  return apiFetch<ShipDeparture[]>('/api/departures', { signal });
}

export function createPassengerMessage(
  departureId: number,
  text: string,
): Promise<PassengerMessage> {
  return apiFetch<PassengerMessage>(`/api/departures/${departureId}/messages`, {
    method: 'POST',
    body: { text },
  });
}

export function updatePassengerMessage(
  message: Pick<PassengerMessage, 'id' | 'departureId'>,
  text: string,
): Promise<PassengerMessage> {
  return apiFetch<PassengerMessage>(
    `/api/departures/${message.departureId}/messages/${message.id}`,
    { method: 'PUT', body: { text } },
  );
}

export async function hidePassengerMessage(
  message: Pick<PassengerMessage, 'id' | 'departureId'>,
): Promise<void> {
  await apiFetch<null>(`/api/departures/${message.departureId}/messages/${message.id}/hide`, {
    method: 'POST',
  });
}
