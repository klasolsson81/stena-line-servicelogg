import { Circle, Diamond, TriangleAlert } from 'lucide-react';

export type ProblemSeverity = 'High' | 'Medium' | 'Low';

const severities = {
  High: { label: 'Hög', Icon: TriangleAlert, color: 'text-high' },
  Medium: { label: 'Medel', Icon: Diamond, color: 'text-medium' },
  Low: { label: 'Låg', Icon: Circle, color: 'text-low' },
};

// Colour, shape and text together, so the severity never depends on colour alone. Stacked is the
// column to the left in a list, inline is for tables and details.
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
