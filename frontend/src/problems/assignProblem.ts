import { apiFetch } from '../lib/apiClient';
import type { Problem } from './problem';

export interface AssignRequest {
  id: string;
  assigneeName: string;
}

export function assignProblem({ id, assigneeName }: AssignRequest): Promise<Problem> {
  return apiFetch<Problem>(`/api/problems/${id}/assignee`, {
    method: 'PUT',
    body: { assigneeName },
  });
}
