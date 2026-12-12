import { CircleCheck } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Notice } from '../components/Notice';
import { Severity } from '../components/Severity';
import { formatDateTime } from '../lib/time';
import type { Problem } from './problem';
import {
  categoryLabels,
  closedProblemTexts,
  savedProblemTexts as texts,
  statusLabels,
} from './texts';

// The receipt in the overview after V-3 has logged a problem or V-5 has closed one: what it was, and
// where and when it was logged or how it was closed, as the API answered. The focus moves to it, since
// the button is gone, and a screen reader then reads it.
export function SavedProblemNotice({ problem }: { problem: Problem }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => ref.current?.focus(), []);

  const departure = problem.reportedDeparture;
  const closed = problem.status !== 'Open';
  return (
    <Notice ref={ref} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
      <p>
        <strong>{closed ? closedProblemTexts.title : texts.title}</strong>
      </p>
      {/* A long text continues beside Severity, which is centred on the first line. */}
      <p className="flex items-start gap-2">
        <span className="flex h-lh shrink-0 items-center">
          <Severity severity={problem.severity} />
        </span>
        {/* Without the space a screen reader reads "MedelHytt". */}{' '}
        <span className="min-w-0">
          {texts.what(categoryLabels[problem.category], problem.location)}
        </span>
      </p>
      {closed ? (
        <p>{closedProblemTexts.outcome(statusLabels[problem.status], problem.closingNote)}</p>
      ) : (
        <p>
          {texts.where(
            formatDateTime(problem.createdAt),
            problem.unitName,
            departure
              ? {
                  time: formatDateTime(departure.departsAt),
                  from: departure.from,
                  to: departure.to,
                }
              : undefined,
          )}
        </p>
      )}
    </Notice>
  );
}
