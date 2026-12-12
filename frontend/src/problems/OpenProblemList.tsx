import { useId } from 'react';
import { Link } from 'react-router';
import { Severity } from '../components/Severity';
import { severities } from '../components/severityStyles';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import type { Problem } from './problem';
import { categoryLabels, overviewTexts as texts } from './texts';

// The unit's open problems in the order the API gives them. Each row leads to the problem in V-4.
export function OpenProblemList({ problems }: { problems: Problem[] }) {
  const headingId = useId();
  return (
    <section className="flex flex-col gap-2">
      <div className="flex items-baseline justify-between gap-3 px-1">
        <h2 id={headingId} className="text-lg font-bold">
          {texts.listTitle} <span className="font-normal text-text-muted">{problems.length}</span>
        </h2>
        <span className="text-sm text-text-muted">{texts.order}</span>
      </div>
      {problems.length === 0 ? (
        <p className="text-text-muted">{texts.empty}</p>
      ) : (
        <ul
          aria-labelledby={headingId}
          className="divide-y divide-line overflow-hidden rounded border border-line bg-surface"
        >
          {problems.map((problem) => (
            <li key={problem.id}>
              <ProblemRow problem={problem} />
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

function ProblemRow({ problem }: { problem: Problem }) {
  return (
    <Link
      to={paths.problem(problem.id)}
      className={`flex flex-col gap-1 border-l-4 px-4 py-3 text-text no-underline outline-inset hover:bg-bg ${severities[problem.severity].edge}`}
    >
      <span className="flex items-center justify-between gap-3">
        <Severity severity={problem.severity} />{' '}
        <span className="text-sm text-text-muted">{formatDateTime(problem.createdAt)}</span>
      </span>{' '}
      <span className="mt-1 text-lg leading-tight font-bold wrap-break-word">
        {problem.location}
      </span>{' '}
      <span className="wrap-break-word">{problem.description}</span>{' '}
      <span className="mt-1 flex flex-wrap gap-x-3 text-sm text-text-muted">
        <span>{categoryLabels[problem.category]}</span> <span>{problem.createdByName}</span>
      </span>
      {problem.assigneeName && (
        <span className="text-sm text-text-muted">{texts.assignee(problem.assigneeName)}</span>
      )}
    </Link>
  );
}
