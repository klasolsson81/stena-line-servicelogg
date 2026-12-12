import type { UseQueryResult } from '@tanstack/react-query';
import { useId } from 'react';
import { Link } from 'react-router';
import type { UnitType } from '../auth/session';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { unitTexts as texts } from './texts';
import type { RouteUnit, UnitRef } from './units';

interface UnitPickerProps {
  ships: UseQueryResult<RouteUnit[]>;
  terminals: UseQueryResult<RouteUnit[]>;
  selected: UnitRef | undefined;
  hrefFor: (unit: UnitRef) => string;
}

// The route manager's choice between the route's ships and terminals, as links so that each unit has
// an address of its own (AK-1.2.2).
export function UnitPicker({ ships, terminals, selected, hrefFor }: UnitPickerProps) {
  const headingId = useId();
  return (
    <nav aria-labelledby={headingId} className="flex flex-col gap-3">
      <h2 id={headingId} className="text-lg font-bold">
        {texts.title}
      </h2>
      <UnitGroup
        title={texts.ships}
        type="Ship"
        query={ships}
        selected={selected}
        hrefFor={hrefFor}
      />
      <UnitGroup
        title={texts.terminals}
        type="Terminal"
        query={terminals}
        selected={selected}
        hrefFor={hrefFor}
      />
    </nav>
  );
}

interface UnitGroupProps {
  title: string;
  type: UnitType;
  query: UseQueryResult<RouteUnit[]>;
  selected: UnitRef | undefined;
  hrefFor: (unit: UnitRef) => string;
}

function UnitGroup({ title, type, query, selected, hrefFor }: UnitGroupProps) {
  return (
    <div className="flex flex-col gap-1">
      <h3 className="text-sm font-bold text-text-muted">{title}</h3>
      <QueryState query={query} skeleton={<Skeleton className="h-11" />}>
        {(units) => (
          <ul className="flex flex-wrap gap-2 md:flex-col md:gap-1">
            {units.map(({ id, name }) => {
              const isSelected = selected?.type === type && selected.id === id;
              return (
                <li key={id} className="flex">
                  <Link
                    to={hrefFor({ type, id })}
                    aria-current={isSelected ? 'page' : undefined}
                    className={`inline-flex min-h-tap w-full items-center rounded border px-3 font-bold text-text no-underline ${
                      isSelected
                        ? 'border-accent bg-accent-subtle'
                        : 'border-line bg-surface hover:bg-bg'
                    }`}
                  >
                    {name}
                  </Link>
                </li>
              );
            })}
          </ul>
        )}
      </QueryState>
    </div>
  );
}
