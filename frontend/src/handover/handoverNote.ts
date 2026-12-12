import type { UnitType } from '../auth/session';

// HandoverNoteDto in the API. The time is UTC and is shown in Europe/Stockholm.
export interface HandoverNote {
  id: string;
  text: string;
  authorName: string;
  createdAt: string;
}

// CreateHandoverNoteRequest in the API: only the text. The server takes the unit, the author and the
// time from the token and the clock.
export interface NewHandoverNote {
  text: string;
}

// The longest text that CreateHandoverNoteRequest accepts. The field stops there, so the text is never
// too long, also without the spaces around it.
export const maxLength = 1000;

// A unit that the route manager has chosen. For everyone else the API reads the unit from the token.
export interface ChosenUnit {
  type: UnitType;
  id: number;
}

// The query cache's key for the latest note. The cache is emptied when the session ends (lib/queryClient.ts).
export const latestHandoverNoteKey = (unit?: ChosenUnit) =>
  ['handover-notes', 'latest', unit ?? 'own'] as const;

// What V-6 passes to the overview after a save, so that the overview confirms it once.
export interface SavedHandoverNoteState {
  savedHandoverNote: true;
}
