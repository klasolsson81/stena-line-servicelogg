import { apiFetch } from '../lib/apiClient';
import type { NewProblem, Problem } from './problem';

export function createProblem(problem: NewProblem): Promise<Problem> {
  return apiFetch<Problem>('/api/problems', { method: 'POST', body: problem });
}
