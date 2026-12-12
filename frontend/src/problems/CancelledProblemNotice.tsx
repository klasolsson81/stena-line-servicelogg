import { Info } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Notice } from '../components/Notice';
import { similarProblemTexts as texts } from './texts';

// What V-3 passes to the overview when the user cancels because a similar problem exists.
export interface CancelledProblemState {
  nothingSaved: true;
}

// The answer to Avbryt in V-3: nothing was saved, and the similar problem is in the list. The focus moves
// to it, since the button that was pressed is gone, and a screen reader then reads it.
export function CancelledProblemNotice() {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => ref.current?.focus(), []);

  return (
    <Notice ref={ref} icon={<Info aria-hidden="true" size={24} />} role="status">
      <p>
        <strong>{texts.cancelled}</strong>
      </p>
    </Notice>
  );
}
