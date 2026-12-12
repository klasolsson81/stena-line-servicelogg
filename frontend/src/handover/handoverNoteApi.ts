import { apiFetch } from '../lib/apiClient';
import { unitSearch, type UnitRef } from '../units/units';
import type { HandoverNote, NewHandoverNote } from './handoverNote';

// Null when the unit has no note yet (204).
export function fetchLatestHandoverNote(
  unit?: UnitRef,
  signal?: AbortSignal,
): Promise<HandoverNote | null> {
  const query = unit ? unitSearch(unit) : '';
  return apiFetch<HandoverNote | null>(`/api/handover-notes/latest${query}`, { signal });
}

export function createHandoverNote(note: NewHandoverNote): Promise<HandoverNote> {
  return apiFetch<HandoverNote>('/api/handover-notes', { method: 'POST', body: note });
}
