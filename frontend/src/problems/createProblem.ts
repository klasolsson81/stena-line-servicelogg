import { apiFetch } from '../lib/apiClient';
import type { Problem, ProblemFields } from './problem';

export function createProblem(problem: ProblemFields): Promise<Problem> {
  return apiFetch<Problem>('/api/problems', { method: 'POST', body: problem });
}
