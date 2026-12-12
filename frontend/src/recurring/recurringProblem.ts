import { useQuery } from '@tanstack/react-query';
import { apiFetch } from '../lib/apiClient';
import type { Problem, ProblemCategory } from '../problems/problem';
import { problemKey } from '../problems/problem';

// RecurringProblemDto in the API. problemIds are the newest first and lead to GET /api/problems/{id}.
export interface RecurringProblem {
  category: ProblemCategory;
  location: string;
  count: number;
  openCount: number;
  lastReportedAt: string;
  problemIds: string[];
}

// The days back from now that are counted (KF-4, 30 nov 6). The server counts, this is for the heading.
export const windowDays = 30;

export function useRecurringProblems(shipId: number) {
  return useQuery({
    queryKey: ['recurring-problems', shipId],
    queryFn: ({ signal }) =>
      apiFetch<RecurringProblem[]>(`/api/recurring-problems?shipId=${shipId}`, { signal }),
  });
}

// The occurrences share the cache with the single problem, so a problem that is already read is not fetched again.
export function problemQuery(id: string) {
  return {
    queryKey: problemKey(id),
    queryFn: ({ signal }: { signal: AbortSignal }) =>
      apiFetch<Problem>(`/api/problems/${id}`, { signal }),
  };
}
