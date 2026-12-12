import { QueryClient } from '@tanstack/react-query';
import { getSession, subscribe } from '../auth/session';

// No automatic retry: apiFetch already waits up to its timeout, and the error with Försök igen
// is shown at once instead of after several silent attempts.
export function createQueryClient() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  // The next user on the same device must not see the previous user's data.
  subscribe(() => {
    if (!getSession()) queryClient.clear();
  });
  return queryClient;
}
