import { formatDayWithYear, formatTime } from '../lib/time';
import type { Problem } from '../problems/problem';
import { categoryLabels, statusLabels } from '../problems/texts';
import { archiveTexts } from './texts';

const texts = archiveTexts.table;
const header = 'px-3 py-3 text-left font-bold';
const cell = 'px-3 py-3 align-top';

const columns = [
  texts.closed,
  texts.unit,
  texts.category,
  texts.location,
  texts.description,
  texts.status,
  texts.closingNote,
  texts.closedBy,
];

// Only text: there is nothing to press in the archive (AK-3.2.2).
export function ArchiveTable({ problems }: { problems: Problem[] }) {
  return (
    <div
      role="region"
      aria-label={texts.caption}
      tabIndex={0}
      className="overflow-x-auto rounded border border-line bg-surface"
    >
      <table className="w-full text-sm">
        <caption className="sr-only">{texts.caption}</caption>
        <thead>
          <tr className="border-b border-line-strong">
            {columns.map((label) => (
              <th key={label} scope="col" className={header}>
                {label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {problems.map((problem) => (
            <tr key={problem.id} className="border-b border-line last:border-b-0">
              <td className={`${cell} whitespace-nowrap`}>
                {formatDayWithYear(problem.closedAt!)}
                <br />
                <span className="text-text-muted">{formatTime(problem.closedAt!)}</span>
              </td>
              <td className={cell}>{problem.unitName}</td>
              <td className={cell}>{categoryLabels[problem.category]}</td>
              <td className={`${cell} font-bold wrap-break-word`}>{problem.location}</td>
              <td className={`${cell} min-w-48 wrap-break-word`}>{problem.description}</td>
              <td className={cell}>{statusLabels[problem.status]}</td>
              <td className={`${cell} min-w-48 wrap-break-word`}>{problem.closingNote}</td>
              <td className={cell}>{problem.closedByName}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
