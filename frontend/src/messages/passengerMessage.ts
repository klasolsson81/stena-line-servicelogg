// PassengerMessageDto in the API, only for the shift leader on the ship. The times are UTC and are
// shown in Europe/Stockholm.
export interface PassengerMessage {
  id: string;
  departureId: number;
  text: string;
  isHidden: boolean;
  authorName: string;
  createdAt: string;
  changedByName: string | null;
  changedAt: string | null;
}

// ShipDepartureDto in the API. The current departure comes first.
export interface ShipDeparture {
  id: number;
  code: string;
  from: string;
  to: string;
  departsAt: string;
  arrivesAt: string;
  isCurrent: boolean;
  messages: PassengerMessage[];
}

// The longest text that the API accepts, counted as the API counts it: in UTF-16 units after trim.
export const maxLength = 200;

// The query cache's key for the ship's departures. The cache is emptied when the session ends
// (lib/queryClient.ts).
export const shipDeparturesKey = ['departures'] as const;
