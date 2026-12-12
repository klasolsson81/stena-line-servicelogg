import { Circle, Diamond, TriangleAlert } from 'lucide-react';

export type ProblemSeverity = 'High' | 'Medium' | 'Low';

// Colour, shape and text together, so the severity never depends on colour alone. selected is the
// chosen option in a form: white text on the solid colour. edge is the coloured edge of a row in a list.
export const severities = {
  High: {
    label: 'Hög',
    Icon: TriangleAlert,
    color: 'text-high',
    edge: 'border-l-high',
    selected: 'peer-checked:border-high peer-checked:bg-high peer-checked:text-on-severity',
  },
  Medium: {
    label: 'Medel',
    Icon: Diamond,
    color: 'text-medium',
    edge: 'border-l-medium',
    selected: 'peer-checked:border-medium peer-checked:bg-medium peer-checked:text-on-severity',
  },
  Low: {
    label: 'Låg',
    Icon: Circle,
    color: 'text-low',
    edge: 'border-l-low',
    selected: 'peer-checked:border-low peer-checked:bg-low peer-checked:text-on-severity',
  },
} satisfies Record<ProblemSeverity, object>;
