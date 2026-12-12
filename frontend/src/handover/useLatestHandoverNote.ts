import { useQuery } from '@tanstack/react-query';
import { latestHandoverNoteKey, type ChosenUnit } from './handoverNote';
import { fetchLatestHandoverNote } from './handoverNoteApi';

// A note is written once per shift, so the one that V-6 has just saved is shown without asking again.
const FRESH_FOR_MS = 30_000;

export function useLatestHandoverNote(unit?: ChosenUnit) {
  return useQuery({
    queryKey: latestHandoverNoteKey(unit),
    queryFn: ({ signal }) => fetchLatestHandoverNote(unit, signal),
    staleTime: FRESH_FOR_MS,
  });
}
