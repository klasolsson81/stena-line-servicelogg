import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useLocation } from 'react-router';
import { problemKey, type Problem } from './problem';

// What V-3 or V-5 passes to the overview after a save or a close: only the id. The problem is in
// the query cache, which is emptied when the session ends, so a history entry never holds a problem
// for the next user.
export interface SavedProblemState {
  savedProblemId: string;
}

// The problem that V-3 has just saved or V-5 has just closed, for the receipt in the overview. The
// receipt is shown once: the problem is taken out of the cache when it is shown, so the id in the
// history entry then finds nothing.
export function useSavedProblem(): Problem | undefined {
  const location = useLocation();
  const queryClient = useQueryClient();
  const id = (location.state as Partial<SavedProblemState> | null)?.savedProblemId;
  const [problem] = useState(() =>
    id ? queryClient.getQueryData<Problem>(problemKey(id)) : undefined,
  );

  useEffect(() => {
    if (id) queryClient.removeQueries({ queryKey: problemKey(id), exact: true });
  }, [id, queryClient]);

  return problem;
}
