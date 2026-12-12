import { Info } from 'lucide-react';
import { useSearchParams } from 'react-router';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { ReadOnlyNotice } from '../components/ReadOnlyNotice';
import { Skeleton } from '../components/Skeleton';
import { formatDay, formatDayWithYear } from '../lib/time';
import { RecurringTable } from '../recurring/RecurringTable';
import { windowDays, useRecurringProblems } from '../recurring/recurringProblem';
import { ShipChoice, shipParam } from '../recurring/ShipChoice';
import { recurringTexts } from '../recurring/texts';
import { useShips, type RouteUnit } from '../units/units';

const dayInMilliseconds = 24 * 60 * 60 * 1000;

export function RecurringProblemsPage() {
  const ships = useShips();
  const [search] = useSearchParams();
  // The ship in the address, and the first ship when the address has none or has one that does not exist.
  const selected =
    ships.data?.find((ship) => String(ship.id) === search.get(shipParam)) ?? ships.data?.[0];
  const now = new Date();
  const from = new Date(now.getTime() - windowDays * dayInMilliseconds);

  return (
    <Page title={recurringTexts.title}>
      <ReadOnlyNotice>{recurringTexts.readOnly}</ReadOnlyNotice>
      <div className="flex flex-wrap items-end justify-between gap-x-6 gap-y-4">
        <p className="text-text-muted">
          {recurringTexts.period(formatDay(from), formatDayWithYear(now))}
        </p>
        <div className="min-w-0 max-sm:w-full">
          <QueryState
            query={ships}
            skeleton={<Skeleton className="h-12 w-64" />}
            isEmpty={(list) => list.length === 0}
            empty={
              <Notice icon={<Info aria-hidden="true" size={24} />}>{recurringTexts.noShips}</Notice>
            }
          >
            {(list) => selected && <ShipChoice ships={list} selected={selected} />}
          </QueryState>
        </div>
      </div>
      {selected && <TopFive ship={selected} />}
      <p className="max-w-prose text-sm text-text-muted">{recurringTexts.explanation}</p>
    </Page>
  );
}

function TopFive({ ship }: { ship: RouteUnit }) {
  const recurring = useRecurringProblems(ship.id);
  return (
    <QueryState
      query={recurring}
      skeleton={<Skeleton className="h-64 w-full" />}
      isEmpty={(rows) => rows.length === 0}
      empty={
        <Notice icon={<Info aria-hidden="true" size={24} />}>
          <p className="font-bold">{recurringTexts.empty.title(ship.name)}</p>
          <p>{recurringTexts.empty.detail}</p>
        </Notice>
      }
    >
      {(rows) => <RecurringTable shipName={ship.name} rows={rows} />}
    </QueryState>
  );
}
