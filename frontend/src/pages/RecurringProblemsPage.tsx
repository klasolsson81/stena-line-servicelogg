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
  const now = new Date();
  const from = new Date(now.getTime() - windowDays * dayInMilliseconds);
  return (
    <Page title={recurringTexts.title}>
      <ReadOnlyNotice>{recurringTexts.readOnly}</ReadOnlyNotice>
      <p className="text-text-muted">
        {recurringTexts.period(formatDay(from), formatDayWithYear(now))}
      </p>
      <QueryState
        query={ships}
        skeleton={<Skeleton className="h-48 w-full" />}
        isEmpty={(list) => list.length === 0}
        empty={
          <Notice icon={<Info aria-hidden="true" size={24} />}>{recurringTexts.noShips}</Notice>
        }
      >
        {(list) => <TopFive ships={list} />}
      </QueryState>
      <p className="max-w-prose text-sm text-text-muted">{recurringTexts.explanation}</p>
    </Page>
  );
}

// The ship in the address, and the first ship when the address has none or has one that does not exist.
function TopFive({ ships }: { ships: RouteUnit[] }) {
  const [search] = useSearchParams();
  const selected = ships.find((ship) => String(ship.id) === search.get(shipParam)) ?? ships[0]!;
  const recurring = useRecurringProblems(selected.id);
  return (
    <div className="flex flex-col gap-4">
      <ShipChoice ships={ships} selected={selected} />
      <QueryState
        query={recurring}
        skeleton={<Skeleton className="h-64 w-full" />}
        isEmpty={(rows) => rows.length === 0}
        empty={
          <Notice icon={<Info aria-hidden="true" size={24} />}>
            <p className="font-bold">{recurringTexts.empty.title(selected.name)}</p>
            <p>{recurringTexts.empty.detail}</p>
          </Notice>
        }
      >
        {(rows) => <RecurringTable shipName={selected.name} rows={rows} />}
      </QueryState>
    </div>
  );
}
