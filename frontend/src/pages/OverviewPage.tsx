import type { UseQueryResult } from '@tanstack/react-query';
import { ArrowRight, Plus } from 'lucide-react';
import { Link, useLocation, useSearchParams } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import { OpenProblemList } from '../problems/OpenProblemList';
import { useOpenProblems, type UnitProblems } from '../problems/openProblems';
import { SavedProblemNotice } from '../problems/SavedProblemNotice';
import { overviewTexts as texts } from '../problems/texts';
import { useSavedProblem } from '../problems/useSavedProblem';
import { UnitPicker } from '../units/UnitPicker';
import { unitFromSearch, unitSearch, useShips, useTerminals, type UnitRef } from '../units/units';

// Each history entry gets its own overview, so Back from the receipt shows the overview without it.
export function OverviewPage() {
  const { key } = useLocation();
  return <Overview key={key} />;
}

function Overview() {
  const { role } = useSignedInSession();
  return role === 'Ruttansvarig' ? <ReadOnlyOverview /> : <UnitOverview />;
}

// Staff and shift leaders: the open problems on the unit in the token. The API reads the unit from
// the token, so nothing in the address is sent (MB-1.3).
function UnitOverview() {
  const { role } = useSignedInSession();
  const savedProblem = useSavedProblem();
  const overview = useOpenProblems();
  return (
    <Page title={overview.data?.unitName ?? texts.title}>
      {savedProblem && <SavedProblemNotice problem={savedProblem} />}
      <UnitProblemsState query={overview} />
      {can(role, 'logProblem') && (
        <BottomActions>
          <Link to={paths.logProblem} className={`${buttonClassName('primary')} w-full md:w-auto`}>
            <Plus aria-hidden="true" size={24} />
            {texts.logProblem}
          </Link>
        </BottomActions>
      )}
    </Page>
  );
}

// The route manager: every ship and terminal in read-only mode, the first ship until another unit
// is chosen. Nothing here creates, edits or closes a problem (AK-1.2.2).
function ReadOnlyOverview() {
  const [search] = useSearchParams();
  const ships = useShips();
  const terminals = useTerminals();
  const firstShip = ships.data?.[0];
  const selected: UnitRef | undefined =
    unitFromSearch(search) ?? (firstShip && { type: 'Ship', id: firstShip.id });
  const overview = useOpenProblems(selected, selected !== undefined);

  return (
    <Page title={overview.data?.unitName ?? texts.title}>
      <p className="text-text-muted">{texts.readOnly}</p>
      <div className="flex flex-col gap-6 md:grid md:grid-cols-[16rem_minmax(0,1fr)] md:items-start md:gap-8">
        <UnitPicker
          ships={ships}
          terminals={terminals}
          selected={selected}
          hrefFor={(unit) => paths.overview + unitSearch(unit)}
        />
        {/* Until the ships have come there is no unit to show, and their error is shown here. */}
        {selected ? (
          <UnitProblemsState query={overview} />
        ) : (
          <QueryState query={ships} skeleton={<ListSkeleton />}>
            {() => <p className="text-text-muted">{texts.empty}</p>}
          </QueryState>
        )}
      </div>
    </Page>
  );
}

function UnitProblemsState({ query }: { query: UseQueryResult<UnitProblems> }) {
  return (
    <QueryState query={query} skeleton={<ListSkeleton />}>
      {(overview) => (
        <div className="flex flex-col gap-4">
          {overview.currentDeparture && <CurrentDeparture overview={overview} />}
          <OpenProblemList problems={overview.problems} />
        </div>
      )}
    </QueryState>
  );
}

function CurrentDeparture({ overview }: { overview: UnitProblems }) {
  const { departsAt, from, to } = overview.currentDeparture!;
  return (
    <div>
      <p>{texts.departure(formatDateTime(departsAt))}</p>
      <p className="inline-flex flex-wrap items-center gap-x-2">
        {from} <ArrowRight aria-hidden="true" size={18} />{' '}
        <span className="sr-only">{texts.to}</span> {to}
      </p>
    </div>
  );
}

function ListSkeleton() {
  return (
    <div className="flex flex-col gap-2">
      <Skeleton className="h-6 w-40" />
      <Skeleton className="h-28" />
      <Skeleton className="h-28" />
    </div>
  );
}
