import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { problemKey, type Problem } from './problem';

// What V-3 passes to the overview after a save: only the id. The problem is in the query cache, which
// is emptied when the session ends, so a history entry never holds a problem for the next user.
export interface SavedProblemState {
  savedProblemId: string;
}

// The problem that V-3 has just saved, for the receipt in the overview. The receipt is shown once:
// the id is removed from the history entry at once, so Back never shows it again.
export function useSavedProblem(): Problem | undefined {
  const location = useLocation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const id = (location.state as Partial<SavedProblemState> | null)?.savedProblemId;
  const [problem] = useState(() =>
    id ? queryClient.getQueryData<Problem>(problemKey(id)) : undefined,
  );

  useEffect(() => {
    if (id) void navigate(location.pathname, { replace: true, state: null });
  }, [id, location.pathname, navigate]);

  return problem;
}
