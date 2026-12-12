import { Check } from 'lucide-react';
import { useId } from 'react';
import { Link } from 'react-router';
import type { UnitType } from '../auth/session';
import { unitTexts as texts } from './texts';
import type { RouteUnit, RouteUnits, UnitRef } from './units';

interface UnitPickerProps {
  units: RouteUnits;
  selected: UnitRef | undefined;
  hrefFor: (unit: UnitRef) => string;
}

// The route manager's choice between the route's ships and terminals, as links so that each unit has
// an address of its own (AK-1.2.2).
export function UnitPicker({ units, selected, hrefFor }: UnitPickerProps) {
  const headingId = useId();
  return (
    <nav aria-labelledby={headingId} className="flex flex-col gap-3">
      <h2 id={headingId} className="text-lg font-bold">
        {texts.title}
      </h2>
      <UnitGroup
        title={texts.ships}
        type="Ship"
        units={units.ships}
        selected={selected}
        hrefFor={hrefFor}
      />
      <UnitGroup
        title={texts.terminals}
        type="Terminal"
        units={units.terminals}
        selected={selected}
        hrefFor={hrefFor}
      />
    </nav>
  );
}

interface UnitGroupProps {
  title: string;
  type: UnitType;
  units: RouteUnit[];
  selected: UnitRef | undefined;
  hrefFor: (unit: UnitRef) => string;
}

// The selected unit has a check and a thicker edge besides the colour (WCAG 1.4.1).
function UnitGroup({ title, type, units, selected, hrefFor }: UnitGroupProps) {
  return (
    <div className="flex flex-col gap-1">
      <h3 className="text-sm font-bold text-text-muted">{title}</h3>
      <ul className="flex flex-wrap gap-2 md:flex-col md:gap-1">
        {units.map(({ id, name }) => {
          const isSelected = selected?.type === type && selected.id === id;
          return (
            <li key={id} className="flex">
              <Link
                to={hrefFor({ type, id })}
                aria-current={isSelected ? 'page' : undefined}
                className={`inline-flex min-h-tap w-full items-center justify-between gap-2 rounded px-3 font-bold text-text no-underline ${
                  isSelected
                    ? 'border-2 border-accent bg-accent-subtle'
                    : 'border border-line bg-surface hover:bg-bg'
                }`}
              >
                {name}
                {isSelected && <Check aria-hidden="true" size={20} className="shrink-0" />}
              </Link>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
