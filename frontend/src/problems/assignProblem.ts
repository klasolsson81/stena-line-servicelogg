import { apiFetch } from '../lib/apiClient';
import type { Problem } from './problem';

export function assignProblem({
  id,
  assigneeName,
}: {
  id: string;
  assigneeName: string;
}): Promise<Problem> {
  return apiFetch<Problem>(`/api/problems/${id}/assignee`, {
    method: 'PUT',
    body: { assigneeName },
  });
}
