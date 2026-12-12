import { Search } from 'lucide-react';
import { useEffect, useRef, type FormEvent } from 'react';
import { buttonClassName } from '../components/button';
import { SelectField } from '../components/SelectField';
import { TextField } from '../components/TextField';
import { problemCategories } from '../problems/problem';
import { categoryLabels, statusLabels } from '../problems/texts';
import { useShips, useTerminals } from '../units/units';
import { sameFilters, searchFromFilters, type ArchiveFilters, type ArchivePeriod } from './archive';
import { archiveTexts } from './texts';

const texts = archiveTexts.filters;

function filtersOf(form: HTMLFormElement): ArchiveFilters {
  const data = new FormData(form);
  const field = (name: keyof ArchiveFilters) => String(data.get(name) ?? '');
  return {
    q: field('q'),
    unit: field('unit'),
    category: field('category') as ArchiveFilters['category'],
    status: field('status') as ArchiveFilters['status'],
    period: field('period') as ArchivePeriod,
  };
}

// The form only says what to search for when the user presses Sök, so that the table does not change while they
// are still choosing.
export function ArchiveFilterForm({
  filters,
  onSearch,
}: {
  filters: ArchiveFilters;
  onSearch: (filters: ArchiveFilters) => void;
}) {
  const ships = useShips();
  const terminals = useTerminals();

  const form = useRef<HTMLFormElement>(null);

  // The fields are not controlled, so a search by the user leaves them as they are, and so does the focus. When
  // the filters change from the outside (Bakåt or Framåt) the form no longer shows them, and the fields are set
  // to them. A reset would not do, since React does not move the default of a select after it has been made.
  const shown = searchFromFilters(filters).toString();
  useEffect(() => {
    const element = form.current;
    if (!element || sameFilters(filtersOf(element), filters)) return;
    for (const [name, value] of Object.entries(filters)) {
      (element.elements.namedItem(name) as HTMLInputElement | HTMLSelectElement).value = value;
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `shown` says what `filters` says.
  }, [shown]);

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    onSearch(filtersOf(event.currentTarget));
  };

  return (
    <form
      ref={form}
      role="search"
      aria-label={texts.legend}
      onSubmit={submit}
      className="grid gap-4 md:grid-cols-2 lg:grid-cols-4"
    >
      <div className="md:col-span-2 lg:col-span-4">
        <TextField
          label={texts.q}
          name="q"
          type="search"
          placeholder={texts.qPlaceholder}
          defaultValue={filters.q}
          maxLength={100}
        />
      </div>
      {/* A select takes its value from defaultValue only when it is made, so it is made again when the units that
          the address may name have arrived. */}
      <SelectField
        key={`${ships.isSuccess}-${terminals.isSuccess}`}
        label={texts.unit}
        name="unit"
        defaultValue={filters.unit}
        hint={ships.isError || terminals.isError ? texts.unitsFailed : undefined}
      >
        <option value="">{texts.allUnits}</option>
        <UnitGroup label={texts.ships} type="ship" units={ships.data} />
        <UnitGroup label={texts.terminals} type="terminal" units={terminals.data} />
      </SelectField>
      <SelectField label={texts.category} name="category" defaultValue={filters.category}>
        <option value="">{texts.allCategories}</option>
        {problemCategories.map((category) => (
          <option key={category} value={category}>
            {categoryLabels[category]}
          </option>
        ))}
      </SelectField>
      <SelectField label={texts.status} name="status" defaultValue={filters.status}>
        <option value="">{texts.allStatuses}</option>
        <option value="Fixed">{statusLabels.Fixed}</option>
        <option value="CannotBeFixedOnboard">{statusLabels.CannotBeFixedOnboard}</option>
      </SelectField>
      <SelectField label={texts.period} name="period" defaultValue={filters.period}>
        {Object.entries(archiveTexts.periods).map(([value, label]) => (
          <option key={value} value={value}>
            {label}
          </option>
        ))}
      </SelectField>
      <div className="md:col-span-2 lg:col-span-4">
        <button type="submit" className={buttonClassName('primary')}>
          <Search aria-hidden="true" size={22} />
          {texts.submit}
        </button>
      </div>
    </form>
  );
}

function UnitGroup({
  label,
  type,
  units,
}: {
  label: string;
  type: 'ship' | 'terminal';
  units: { id: number; name: string }[] | undefined;
}) {
  if (!units?.length) return null;
  return (
    <optgroup label={label}>
      {units.map((unit) => (
        <option key={unit.id} value={`${type}:${unit.id}`}>
          {unit.name}
        </option>
      ))}
    </optgroup>
  );
}
