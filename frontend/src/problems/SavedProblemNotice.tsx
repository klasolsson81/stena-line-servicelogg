import { CircleCheck } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Notice } from '../components/Notice';
import { severities } from '../components/severityStyles';
import { formatDateTime } from '../lib/time';
import type { Problem } from './problem';
import { categoryLabels, savedProblemTexts as texts } from './texts';

// What V-3 passes to the overview in the router's state after a save.
export interface SavedProblemState {
  savedProblem: Problem;
}

// The receipt in the overview after a save: what was saved, and where and when, as the API answered.
// The focus moves to it, since the button that saved is gone, and a screen reader then reads it.
export function SavedProblemNotice({ problem }: { problem: Problem }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => ref.current?.focus(), []);

  const departure = problem.reportedDeparture;
  const where = [
    texts.loggedAt(formatDateTime(problem.createdAt), problem.unitName),
    departure && texts.departure(formatDateTime(departure.departsAt), departure.from, departure.to),
  ]
    .filter(Boolean)
    .join(', ');

  return (
    <Notice ref={ref} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
      <p>
        <strong className="block">{texts.title}</strong> {categoryLabels[problem.category]},{' '}
        {problem.location}, {severities[problem.severity].label}.
      </p>
      <p>{where}.</p>
    </Notice>
  );
}
