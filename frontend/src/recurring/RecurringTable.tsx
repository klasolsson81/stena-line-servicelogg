import { Fragment, useState } from 'react';
import { formatDay } from '../lib/time';
import { categoryLabels } from '../problems/texts';
import { Occurrences, linkButton } from './Occurrences';
import type { RecurringProblem } from './recurringProblem';
import { recurringTexts } from './texts';

const header = 'px-3 py-3 text-left font-bold';
const number = 'text-right tabular-nums';
const cell = 'px-3 py-3 align-middle';
// The rank and the date are left out on a phone, where the table has room for the rest.
const fromTablet = 'hidden md:table-cell';

export function RecurringTable({ shipName, rows }: { shipName: string; rows: RecurringProblem[] }) {
  const texts = recurringTexts.table;
  return (
    <div
      role="region"
      aria-label={texts.caption(shipName)}
      tabIndex={0}
      className="overflow-x-auto rounded border border-line bg-surface"
    >
      <table className="w-full text-sm">
        <caption className="sr-only">{texts.caption(shipName)}</caption>
        <thead>
          <tr className="border-b border-line-strong">
            <th scope="col" className={`${header} ${fromTablet}`}>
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
            <th scope="col" className={`${header} ${number} ${fromTablet}`}>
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
            <Row key={row.problemIds[0]} rank={index + 1} row={row} />
          ))}
        </tbody>
      </table>
    </div>
  );
}

function Row({ rank, row }: { rank: number; row: RecurringProblem }) {
  const [open, setOpen] = useState(false);
  const [showAll, setShowAll] = useState(false);
  const texts = recurringTexts.table;
  return (
    <Fragment>
      <tr className="border-b border-line last:border-b-0">
        <td className={`${cell} ${fromTablet}`}>{rank}</td>
        <td className={cell}>{categoryLabels[row.category]}</td>
        <td className={`${cell} font-bold wrap-break-word`}>{row.location}</td>
        <td className={`${cell} ${number}`}>{row.count}</td>
        <td className={`${cell} ${number} ${fromTablet}`}>{formatDay(row.lastReportedAt)}</td>
        <td className={`${cell} ${number}`}>{row.openCount}</td>
        <td className={cell}>
          <button
            type="button"
            aria-expanded={open}
            onClick={() => setOpen(!open)}
            className={`${linkButton} whitespace-nowrap`}
          >
            {open ? texts.hideDetails : texts.showDetails}
          </button>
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
