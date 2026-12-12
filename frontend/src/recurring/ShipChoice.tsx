import { Link } from 'react-router';
import type { RouteUnit } from '../units/units';
import { recurringTexts } from './texts';

export const shipParam = 'fartyg';

// Links and not a list, since there are two ships: one press instead of two (docs/05-design, Avvikelser).
export function ShipChoice({ ships, selected }: { ships: RouteUnit[]; selected: RouteUnit }) {
  return (
    <nav aria-labelledby="ship-choice-label" className="flex flex-col gap-1">
      <span id="ship-choice-label" className="text-sm font-bold text-text-muted">
        {recurringTexts.shipChoice}
      </span>
      <ul className="flex flex-wrap gap-2">
        {ships.map((ship) => (
          <li key={ship.id} className="flex">
            <Link
              to={{ search: `?${shipParam}=${ship.id}` }}
              aria-current={ship.id === selected.id ? 'true' : undefined}
              className={`inline-flex min-h-tap items-center rounded border px-4 font-bold text-text no-underline ${
                ship.id === selected.id
                  ? 'border-accent bg-accent-subtle'
                  : 'border-line-strong bg-surface hover:bg-bg'
              }`}
            >
              {ship.name}
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
}
