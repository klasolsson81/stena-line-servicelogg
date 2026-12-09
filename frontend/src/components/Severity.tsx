import { severities, type ProblemSeverity } from './severityStyles';

// Stacked is the column to the left in a list, inline is for tables and details.
export function Severity({
  severity,
  stacked = false,
}: {
  severity: ProblemSeverity;
  stacked?: boolean;
}) {
  const { label, Icon, color } = severities[severity];
  return (
    <span
      className={`inline-flex items-center gap-2 font-bold ${color} ${stacked ? 'flex-col text-xs' : 'text-sm'}`}
    >
      <Icon aria-hidden="true" size={22} strokeWidth={2.5} />
      {label}
    </span>
  );
}
