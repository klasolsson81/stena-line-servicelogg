import { useQuery } from '@tanstack/react-query';
import { apiFetch } from '../lib/apiClient';
import { useDebouncedValue } from '../lib/useDebouncedValue';
import type { Problem, ProblemCategory } from './problem';

// Long enough to wait for the end of a word, short enough that the warning is there before the user
// has filled in the severity.
const typingPauseMs = 400;

// Under the key of the problems, so that a change to the problems can refresh it with the rest.
export const similarProblemsKey = ['problems', 'similar'] as const;

// The open problems on the user's unit with the same category and place (UC-1.A3). The API compares the
// place without the spaces around it and without regard to case, so the form sends what the user wrote.
// The answer is only an aid: while it is on its way, and if it fails, the list is empty and the form
// works as without it.
export function useSimilarProblems(category: ProblemCategory | '', location: string): Problem[] {
  const trimmed = location.trim();
  const settled = useDebouncedValue(trimmed, typingPauseMs);
  const { data } = useQuery({
    queryKey: [...similarProblemsKey, category, settled],
    queryFn: ({ signal }) => fetchSimilarProblems(category as ProblemCategory, settled, signal),
    enabled: category !== '' && settled !== '',
    // Another user may have logged or closed a problem since the last time, so the list is read again.
    staleTime: 0,
  });
  // Not for a place that the user has changed since the question was asked.
  return data && category !== '' && trimmed === settled ? data : [];
}

function fetchSimilarProblems(
  category: ProblemCategory,
  location: string,
  signal: AbortSignal,
): Promise<Problem[]> {
  const search = new URLSearchParams({ category, location });
  return apiFetch<Problem[]>(`/api/problems/similar?${search}`, { signal });
}
