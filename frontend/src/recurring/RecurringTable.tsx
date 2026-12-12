import { Fragment, useState } from 'react';
import { formatDay } from '../lib/time';
import { useWideScreen } from '../lib/useWideScreen';
import { categoryLabels } from '../problems/texts';
import { Occurrences, outlinedButton } from './Occurrences';
import type { RecurringProblem } from './recurringProblem';
import { recurringTexts } from './texts';

const texts = recurringTexts.table;
const header = 'px-3 py-3 text-left font-bold';
const number = 'text-right tabular-nums';
const cell = 'px-3 py-3 align-middle';

export function RecurringTable({ shipName, rows }: { shipName: string; rows: RecurringProblem[] }) {
  return useWideScreen() ? (
    <Table shipName={shipName} rows={rows} />
  ) : (
    <Cards shipName={shipName} rows={rows} />
  );
}

// The widths are fixed, so that the columns stay where they are when the details are opened.
function Table({ shipName, rows }: { shipName: string; rows: RecurringProblem[] }) {
  return (
    <div className="rounded border border-line bg-surface">
      <table className="w-full table-fixed text-sm">
        <caption className="sr-only">{texts.caption(shipName)}</caption>
        <colgroup>
          <col className="w-14" />
          <col className="w-44" />
          <col />
          <col className="w-36" />
          <col className="w-32" />
          <col className="w-28" />
          <col className="w-44" />
        </colgroup>
        <thead>
          <tr className="border-b border-line-strong">
            <th scope="col" className={header}>
              {texts.rank}
            </th>
            <th scope="col" className={header}>
              {texts.category}
            </th>
            <th scope="col" className={header}>
              {texts.location}
            </th>
            <th scope="col" className={`${header} ${number}`}>
              {texts.count}
            </th>
            <th scope="col" className={`${header} ${number}`}>
              {texts.lastReported}
            </th>
            <th scope="col" className={`${header} ${number}`}>
              {texts.openNow}
            </th>
            <th scope="col" className={header}>
              <span className="sr-only">{texts.details}</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row, index) => (
            <TableRow key={row.problemIds[0]} rank={index + 1} row={row} />
          ))}
        </tbody>
      </table>
    </div>
  );
}

function TableRow({ rank, row }: { rank: number; row: RecurringProblem }) {
  const [open, setOpen] = useState(false);
  const [showAll, setShowAll] = useState(false);
  return (
    <Fragment>
      <tr className="border-b border-line last:border-b-0">
        <td className={cell}>{rank}</td>
        <td className={cell}>{categoryLabels[row.category]}</td>
        <td className={`${cell} font-bold wrap-break-word`}>{row.location}</td>
        <td className={`${cell} ${number}`}>{row.count}</td>
        <td className={`${cell} ${number}`}>{formatDay(row.lastReportedAt)}</td>
        <td className={`${cell} ${number}`}>{row.openCount}</td>
        <td className={cell}>
          <DetailsButton open={open} onToggle={() => setOpen(!open)} />
        </td>
      </tr>
      {open && (
        <tr className="border-b border-line bg-bg">
          <td colSpan={7} className="px-3 py-3">
            <Occurrences row={row} showAll={showAll} onShowAll={() => setShowAll(true)} />
          </td>
        </tr>
      )}
    </Fragment>
  );
}

// A card for each combination instead of a table row, below the width where a table has room.
function Cards({ shipName, rows }: { shipName: string; rows: RecurringProblem[] }) {
  return (
    <ol aria-label={texts.caption(shipName)} className="flex flex-col gap-3">
      {rows.map((row, index) => (
        <Card key={row.problemIds[0]} rank={index + 1} row={row} />
      ))}
    </ol>
  );
}

function Card({ rank, row }: { rank: number; row: RecurringProblem }) {
  const [open, setOpen] = useState(false);
  const [showAll, setShowAll] = useState(false);
  return (
    <li className="flex flex-col gap-3 rounded border border-line bg-surface p-4">
      <div>
        <p className="text-lg font-bold wrap-break-word">
          <span className="text-text-muted">{rank}. </span>
          {row.location}
        </p>
        <p className="text-text-muted">{categoryLabels[row.category]}</p>
      </div>
      <dl className="grid grid-cols-3 gap-2 text-sm">
        <Figure label={texts.count} value={row.count} />
        <Figure label={texts.openNow} value={row.openCount} />
        <Figure label={texts.lastReported} value={formatDay(row.lastReportedAt)} />
      </dl>
      <DetailsButton open={open} onToggle={() => setOpen(!open)} />
      {open && <Occurrences row={row} showAll={showAll} onShowAll={() => setShowAll(true)} />}
    </li>
  );
}

function Figure({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="flex flex-col-reverse justify-end gap-1">
      <dt className="text-text-muted">{label}</dt>
      <dd className="text-lg font-bold tabular-nums">{value}</dd>
    </div>
  );
}

function DetailsButton({ open, onToggle }: { open: boolean; onToggle: () => void }) {
  return (
    <button
      type="button"
      aria-expanded={open}
      onClick={onToggle}
      className={`${outlinedButton} whitespace-nowrap`}
    >
      {open ? texts.hideDetails : texts.showDetails}
    </button>
  );
}
