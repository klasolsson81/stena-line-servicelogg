import { TriangleAlert } from 'lucide-react';
import { useId } from 'react';
import { Link } from 'react-router';
import { Notice } from '../components/Notice';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import type { Problem } from './problem';
import { categoryLabels, similarProblemTexts as texts } from './texts';

// Shown above the buttons in V-3 while an open problem like the one in the form exists. It is a status,
// not an alert, so a screen reader reads it when the user stops typing, and the focus stays in the form.
export function SimilarProblemWarning({ problems }: { problems: Problem[] }) {
  const titleId = useId();
  return (
    <Notice
      role="status"
      labelledBy={titleId}
      icon={<TriangleAlert aria-hidden="true" size={24} className="text-high" />}
    >
      <p id={titleId} className="font-bold">
        {texts.title}
      </p>
      <ul className="flex flex-col gap-1">
        {problems.map((problem) => (
          <li key={problem.id}>
            <Link
              to={paths.problem(problem.id)}
              className="flex min-h-11 flex-col justify-center py-1 font-bold"
            >
              {texts.what(categoryLabels[problem.category], problem.location)}
            </Link>
            <span className="block wrap-break-word">{problem.description}</span>
            <span className="block text-sm text-text-muted">
              {texts.loggedBy(formatDateTime(problem.createdAt), problem.createdByName)}
            </span>
          </li>
        ))}
      </ul>
      <p>{texts.question}</p>
    </Notice>
  );
}
