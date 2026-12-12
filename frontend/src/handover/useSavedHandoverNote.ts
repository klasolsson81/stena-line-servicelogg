import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { savedHandoverNoteKey } from './handoverNote';

// True when V-6 has just saved a note, for the confirmation in the overview. It is shown once: the flag is
// taken out of the cache when it is read, so Back to the overview shows no confirmation.
export function useSavedHandoverNote(): boolean {
  const queryClient = useQueryClient();
  const [saved] = useState(() => queryClient.getQueryData(savedHandoverNoteKey) === true);

  useEffect(() => {
    if (saved) queryClient.removeQueries({ queryKey: savedHandoverNoteKey, exact: true });
  }, [saved, queryClient]);

  return saved;
}
