import { apiFetch } from '../lib/apiClient';
import type { Problem, ProblemFields } from './problem';

export function updateProblem({
  id,
  fields,
}: {
  id: string;
  fields: ProblemFields;
}): Promise<Problem> {
  return apiFetch<Problem>(`/api/problems/${id}`, { method: 'PUT', body: fields });
}
