import { apiFetch } from '../lib/apiClient';
import type { Problem, ProblemStatus } from './problem';

// CloseProblemRequest in the API. The server takes the closer, the time and the departure from the
// token and the clock.
export interface ProblemClosing {
  status: Exclude<ProblemStatus, 'Open'>;
  closingNote: string;
}

export function closeProblem({
  id,
  closing,
}: {
  id: string;
  closing: ProblemClosing;
}): Promise<Problem> {
  return apiFetch<Problem>(`/api/problems/${id}/close`, { method: 'POST', body: closing });
}
