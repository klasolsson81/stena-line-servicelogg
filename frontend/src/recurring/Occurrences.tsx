import { useQueries } from '@tanstack/react-query';
import { ArrowRight } from 'lucide-react';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { Severity } from '../components/Severity';
import { Skeleton } from '../components/Skeleton';
import { ApiError } from '../lib/apiClient';
import { formatDateTime } from '../lib/time';
import type { Problem } from '../problems/problem';
import { statusLabels } from '../problems/texts';
import { problemQuery, type RecurringProblem } from './recurringProblem';
import { recurringTexts } from './texts';

const shownFirst = 3;

const cell = 'px-3 py-2 text-left align-top';

// The occurrences of one combination: the three newest at first, and the rest when the user asks for them.
export function Occurrences({
  row,
  showAll,
  onShowAll,
}: {
  row: RecurringProblem;
  showAll: boolean;
  onShowAll: () => void;
}) {
  const ids = showAll ? row.problemIds : row.problemIds.slice(0, shownFirst);
  const results = useQueries({ queries: ids.map(problemQuery) });
  const failed = results.find((result) => result.isError);
  const problems = results.map((result) => result.data);

  if (failed) {
    return (
      <LoadError
        error={failed.error}
        onRetry={() => results.forEach((r) => r.isError && void r.refetch())}
      />
    );
  }
  if (!problems.every((problem) => problem !== undefined)) {
    return (
      <div role="status">
        <span className="sr-only">Laddar</span>
        <Skeleton className="h-24 w-full" />
      </div>
    );
  }

  const texts = recurringTexts.occurrences;
  return (
    <div className="flex flex-col items-start gap-2">
      <div className="w-full overflow-x-auto">
        <table className="w-full min-w-xl text-sm">
          <caption className="sr-only">{texts.caption(row.location)}</caption>
          <thead>
            <tr className="border-b border-line">
              <th scope="col" className={cell}>
                {texts.departure}
              </th>
              <th scope="col" className={cell}>
                {texts.severity}
              </th>
              <th scope="col" className={cell}>
                {texts.status}
              </th>
              <th scope="col" className={cell}>
                {texts.text}
              </th>
            </tr>
          </thead>
          <tbody>
            {problems.map((problem) => (
              <tr key={problem.id} className="border-b border-line last:border-b-0">
                <td className={cell}>{departureOf(problem)}</td>
                <td className={cell}>
                  <Severity severity={problem.severity} />
                </td>
                <td className={cell}>{statusLabels[problem.status]}</td>
                <td className={`${cell} wrap-break-word`}>
                  {problem.status === 'Open' ? problem.description : problem.closingNote}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {!showAll && row.problemIds.length > shownFirst && (
        <button type="button" onClick={onShowAll} className={linkButton}>
          {texts.showAll(row.problemIds.length)}
        </button>
      )}
    </div>
  );
}

export const linkButton =
  'inline-flex min-h-tap items-center rounded px-2 font-bold text-accent underline underline-offset-3';

function departureOf(problem: Problem) {
  const departure = problem.reportedDeparture;
  if (!departure) return null;
  return (
    <>
      {formatDateTime(departure.departsAt)} {departure.from}
      <ArrowRight aria-hidden="true" size={16} className="mx-1 inline" />
      <span className="sr-only"> {recurringTexts.occurrences.to} </span>
      {departure.to}
    </>
  );
}

function LoadError({ error, onRetry }: { error: Error; onRetry: () => void }) {
  return (
    <Alert>
      <p>{error instanceof ApiError ? error.message : 'Något gick fel.'}</p>
      <button type="button" className={buttonClassName('secondary')} onClick={onRetry}>
        Försök igen
      </button>
    </Alert>
  );
}
