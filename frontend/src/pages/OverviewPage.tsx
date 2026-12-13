import type { UseQueryResult } from '@tanstack/react-query';
import { ArrowRight, Plus } from 'lucide-react';
import { Link, useLocation, useSearchParams } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { BottomActions, BottomActionsSpacer } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { HandoverCard } from '../handover/HandoverCard';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import { OpenProblemList } from '../problems/OpenProblemList';
import { useOpenProblems, type UnitProblems } from '../problems/openProblems';
import { CancelledProblemNotice } from '../problems/CancelledProblemNotice';
import { SavedProblemNotice } from '../problems/SavedProblemNotice';
import { overviewTexts as texts } from '../problems/texts';
import { useCancelledProblem } from '../problems/useCancelledProblem';
import { useSavedProblem } from '../problems/useSavedProblem';
import { UnitPicker } from '../units/UnitPicker';
import { unitTexts } from '../units/texts';
import { unitFromSearch, unitSearch, useRouteUnits, type UnitRef } from '../units/units';

// The route manager has no receipt and keeps the unit picker, and with it the focus, between units.
// For staff and shift leaders each history entry gets its own overview, so Back from the receipt
// shows the overview without it.
export function OverviewPage() {
  const { role } = useSignedInSession();
  const { key } = useLocation();
  return role === 'Ruttansvarig' ? <ReadOnlyOverview /> : <UnitOverview key={key} />;
}

// Staff and shift leaders: the open problems on the unit in the token. The API reads the unit from
// the token, so nothing in the address is sent (MB-1.3). Phone views with the same readable width as
// V-3 to V-6 on a computer. The route manager's overview below keeps the full width.
function UnitOverview() {
  const { role } = useSignedInSession();
  const savedProblem = useSavedProblem();
  const cancelled = useCancelledProblem();
  const overview = useOpenProblems();
  const mayLog = can(role, 'logProblem');
  return (
    <div className="max-w-2xl">
      <Page title={overview.data?.unitName ?? texts.title}>
        {savedProblem && <SavedProblemNotice problem={savedProblem} />}
        {cancelled && <CancelledProblemNotice />}
        <HandoverCard listFailed={overview.data === undefined && overview.error !== null} />
        {mayLog && (
          <BottomActions spacer={false}>
            <Link
              to={paths.logProblem}
              className={`${buttonClassName('primary')} w-full md:w-auto`}
            >
              <Plus aria-hidden="true" size={24} />
              {texts.logProblem}
            </Link>
          </BottomActions>
        )}
        <UnitProblemsState query={overview} />
        {mayLog && <BottomActionsSpacer />}
      </Page>
    </div>
  );
}

// The route manager: every ship and terminal in read-only mode, the first ship until another unit
// is chosen. Nothing here creates, edits or closes a problem (AK-1.2.2). The problems are fetched
// once the units have come, so that a failing network gives one error.
function ReadOnlyOverview() {
  const [search] = useSearchParams();
  const units = useRouteUnits();
  const firstShip = units.data?.ships[0];
  const selected: UnitRef | undefined = units.data
    ? (unitFromSearch(search) ?? (firstShip && { type: 'Ship', id: firstShip.id }))
    : undefined;
  const overview = useOpenProblems(selected, selected !== undefined);

  return (
    <Page title={overview.data?.unitName ?? texts.title}>
      <p className="text-text-muted">{texts.readOnly}</p>
      <QueryState query={units} skeleton={<ListSkeleton />}>
        {(route) => (
          <div className="flex flex-col gap-6 md:grid md:grid-cols-[16rem_minmax(0,1fr)] md:items-start md:gap-8">
            <UnitPicker
              units={route}
              selected={selected}
              hrefFor={(unit) => paths.overview + unitSearch(unit)}
            />
            {selected ? (
              <div className="flex flex-col gap-6">
                <HandoverCard
                  unit={selected}
                  listFailed={overview.data === undefined && overview.error !== null}
                />
                <UnitProblemsState query={overview} />
              </div>
            ) : (
              <p className="text-text-muted">{unitTexts.noUnits}</p>
            )}
          </div>
        )}
      </QueryState>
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
