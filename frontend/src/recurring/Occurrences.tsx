import { useQueries } from '@tanstack/react-query';
import { ArrowRight } from 'lucide-react';
import type { ReactNode } from 'react';
import { QueryState } from '../components/QueryState';
import { Severity } from '../components/Severity';
import { Skeleton } from '../components/Skeleton';
import { formatDateTime } from '../lib/time';
import { useWideScreen } from '../lib/useWideScreen';
import type { Problem } from '../problems/problem';
import { statusLabels } from '../problems/texts';
import { problemQuery, type RecurringProblem } from './recurringProblem';
import { recurringTexts } from './texts';

const shownFirst = 3;
const texts = recurringTexts.occurrences;

const cell = 'px-3 py-2 text-left align-top';

// The same B Fält button as "Visa detaljer": a border and at least 48 px high.
export const outlinedButton =
  'inline-flex min-h-tap items-center justify-center rounded border border-line-strong bg-surface px-4 font-bold text-text hover:bg-bg';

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
  const problems = results.map((result) => result.data);
  const query = {
    data: problems.every((problem) => problem !== undefined) ? problems : undefined,
    error: results.find((result) => result.isError)?.error ?? null,
    refetch: () =>
      Promise.all(results.filter((result) => result.isError).map((result) => result.refetch())),
  };

  return (
    <QueryState query={query} skeleton={<Skeleton className="h-24 w-full" />}>
      {(loaded) => (
        <div className="flex flex-col items-start gap-2">
          <OccurrenceList location={row.location} problems={loaded} />
          {!showAll && row.problemIds.length > shownFirst && (
            <button type="button" onClick={onShowAll} className={outlinedButton}>
              {texts.showAll(row.problemIds.length)}
            </button>
          )}
        </div>
      )}
    </QueryState>
  );
}

function OccurrenceList({ location, problems }: { location: string; problems: Problem[] }) {
  return useWideScreen() ? (
    <OccurrenceTable location={location} problems={problems} />
  ) : (
    <OccurrenceCards location={location} problems={problems} />
  );
}

function OccurrenceTable({ location, problems }: { location: string; problems: Problem[] }) {
  return (
    <table className="w-full table-fixed text-sm">
      <caption className="sr-only">{texts.caption(location)}</caption>
      <thead>
        <tr className="border-b border-line">
          <th scope="col" className={`${cell} w-64`}>
            {texts.departure}
          </th>
          <th scope="col" className={`${cell} w-36`}>
            {texts.severity}
          </th>
          <th scope="col" className={`${cell} w-48`}>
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
            <td className={`${cell} wrap-break-word`}>{textOf(problem)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

// Below the wide screen the fields are stacked, so that nothing has to be scrolled sideways.
function OccurrenceCards({ location, problems }: { location: string; problems: Problem[] }) {
  return (
    <ul aria-label={texts.caption(location)} className="flex w-full flex-col gap-3">
      {problems.map((problem) => (
        <li key={problem.id} className="rounded border border-line bg-surface p-3">
          <dl className="flex flex-col gap-2 text-sm">
            <Field label={texts.departure}>{departureOf(problem)}</Field>
            <Field label={texts.severity}>
              <Severity severity={problem.severity} />
            </Field>
            <Field label={texts.status}>{statusLabels[problem.status]}</Field>
            <Field label={texts.text}>{textOf(problem)}</Field>
          </dl>
        </li>
      ))}
    </ul>
  );
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <dt className="font-bold text-text-muted">{label}</dt>
      <dd className="wrap-break-word">{children}</dd>
    </div>
  );
}

const textOf = (problem: Problem) =>
  problem.status === 'Open' ? problem.description : problem.closingNote;

function departureOf(problem: Problem) {
  const departure = problem.reportedDeparture;
  if (!departure) return null;
  return (
    <>
      {formatDateTime(departure.departsAt)} {departure.from}
      <ArrowRight aria-hidden="true" size={16} className="mx-1 inline" />
      <span className="sr-only"> {texts.to} </span>
      {departure.to}
    </>
  );
}
