import { ApiError } from './apiClient';

interface ApiErrorMessages<M> {
  timeout: M;
  network: M;
  other: M;
}

// The message a view shows for a failed call. Each view gives its own texts and the statuses it
// has a message of its own for; any other status gets the view's other message.
export function apiErrorMessage<M>(
  error: Error | null,
  messages: ApiErrorMessages<M>,
  byStatus: Partial<Record<number, M>>,
): M | null {
  if (!error) return null;
  if (!(error instanceof ApiError)) return messages.other;
  if (error.kind === 'timeout') return messages.timeout;
  if (error.kind === 'network') return messages.network;
  return (error.status !== null && byStatus[error.status]) || messages.other;
}
