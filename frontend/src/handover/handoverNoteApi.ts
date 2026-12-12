import { apiFetch } from '../lib/apiClient';
import type { ChosenUnit, HandoverNote, NewHandoverNote } from './handoverNote';

// Null when the unit has no note yet (204).
export function fetchLatestHandoverNote(
  unit?: ChosenUnit,
  signal?: AbortSignal,
): Promise<HandoverNote | null> {
  const query = unit ? `?${unit.type === 'Ship' ? 'shipId' : 'terminalId'}=${unit.id}` : '';
  return apiFetch<HandoverNote | null>(`/api/handover-notes/latest${query}`, { signal });
}

export function createHandoverNote(note: NewHandoverNote): Promise<HandoverNote> {
  return apiFetch<HandoverNote>('/api/handover-notes', { method: 'POST', body: note });
}
