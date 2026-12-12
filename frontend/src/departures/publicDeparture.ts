// PublicDepartureDto in the API. The times are UTC and are shown in Europe/Stockholm.
export interface PublicDeparture {
  id: number;
  shipName: string;
  from: string;
  to: string;
  departsAt: string;
  arrivesAt: string;
}

// PublicMessageDto: only the text and when it was published, nothing about the staff.
export interface PublicMessage {
  text: string;
  publishedAt: string;
}

// PublicDepartureDetailDto: the departure with the messages that are not hidden, the newest first.
export interface PublicDepartureDetail extends PublicDeparture {
  messages: PublicMessage[];
}

export const publicDeparturesKey = ['public', 'departures'] as const;

export const publicDepartureKey = (id: string) => ['public', 'departures', id] as const;
