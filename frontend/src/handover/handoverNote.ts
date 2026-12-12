import type { UnitRef } from '../units/units';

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

// The query cache's key for the latest note. The cache is emptied when the session ends (lib/queryClient.ts).
export const latestHandoverNoteKey = (unit?: UnitRef) =>
  ['handover-notes', 'latest', unit ?? 'own'] as const;

// V-6 sets this when a note is saved, and the overview takes it away when it shows the confirmation. It is not
// in the history entry, so Back never shows the confirmation again. It is in the query cache, which is emptied when
// the session ends.
export const savedHandoverNoteKey = ['handover-notes', 'saved'] as const;
