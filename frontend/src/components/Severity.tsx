import { SignalHigh, SignalLow, SignalMedium } from 'lucide-react';

export type ProblemSeverity = 'High' | 'Medium' | 'Low';

const severities = {
  High: { label: 'Hög', Icon: SignalHigh, color: 'text-high' },
  Medium: { label: 'Medel', Icon: SignalMedium, color: 'text-medium' },
  Low: { label: 'Låg', Icon: SignalLow, color: 'text-low' },
};

// Colour, icon and text together, so the severity never depends on colour alone. Stacked is the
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
      className={`inline-flex items-center gap-1 font-bold ${color} ${stacked ? 'flex-col text-xs' : 'text-sm'}`}
    >
      <Icon aria-hidden="true" size={stacked ? 22 : 18} strokeWidth={2.5} />
      {label}
    </span>
  );
}
