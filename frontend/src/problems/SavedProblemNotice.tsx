import { CircleCheck } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Notice } from '../components/Notice';
import { Severity } from '../components/Severity';
import { formatDateTime } from '../lib/time';
import type { Problem } from './problem';
import { categoryLabels, savedProblemTexts as texts } from './texts';

// The receipt in the overview after a save: what was saved, and where and when, as the API answered.
// The focus moves to it, since the button that saved is gone, and a screen reader then reads it.
export function SavedProblemNotice({ problem }: { problem: Problem }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => ref.current?.focus(), []);

  const departure = problem.reportedDeparture;
  return (
    <Notice ref={ref} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
      <p>
        <strong>{texts.title}</strong>
      </p>
      {/* A row, so that Severity's icon and the text share a centre line. */}
      <p className="flex flex-wrap items-center gap-x-2">
        <Severity severity={problem.severity} />{' '}
        <span className="min-w-0">
          {texts.what(categoryLabels[problem.category], problem.location)}
        </span>
      </p>
      <p>
        {texts.where(
          formatDateTime(problem.createdAt),
          problem.unitName,
          departure
            ? { time: formatDateTime(departure.departsAt), from: departure.from, to: departure.to }
            : undefined,
        )}
      </p>
    </Notice>
  );
}
