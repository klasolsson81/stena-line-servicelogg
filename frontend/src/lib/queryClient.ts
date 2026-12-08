import { QueryClient } from '@tanstack/react-query';

// No automatic retry: apiFetch already waits up to its timeout, and the error with Försök igen
// is shown at once instead of after several silent attempts.
export function createQueryClient() {
  return new QueryClient({ defaultOptions: { queries: { retry: false } } });
}
