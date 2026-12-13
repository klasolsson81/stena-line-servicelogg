import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';

// What V-3 leaves for the overview when the user cancels because a similar problem exists. It is in the
// query cache, as the problem that was saved is for the receipt, and not in the history entry: the entry
// is shown again on a step Back, and the message is shown once. The cache is emptied when the session ends.
export const cancelledProblemKey = ['problems', 'cancelled'] as const;

export function useCancelledProblem(): boolean {
  const queryClient = useQueryClient();
  const [cancelled] = useState(() => queryClient.getQueryData(cancelledProblemKey) === true);

  useEffect(() => {
    queryClient.removeQueries({ queryKey: cancelledProblemKey, exact: true });
  }, [queryClient]);

  return cancelled;
}
