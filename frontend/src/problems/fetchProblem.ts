import { apiFetch } from '../lib/apiClient';
import type { Problem } from './problem';

export function fetchProblem(id: string, signal?: AbortSignal): Promise<Problem> {
  return apiFetch<Problem>(`/api/problems/${id}`, { signal });
}
