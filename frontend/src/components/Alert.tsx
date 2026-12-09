import { CircleAlert } from 'lucide-react';
import type { ReactNode } from 'react';

// An error that the user must see at once. role="alert" makes a screen reader read it out.
export function Alert({ children }: { children: ReactNode }) {
  return (
    <div
      role="alert"
      className="flex items-start gap-3 rounded border border-line-strong bg-surface p-4"
    >
      <CircleAlert aria-hidden="true" size={24} className="shrink-0 text-high" />
      <div className="flex flex-col items-start gap-3">{children}</div>
    </div>
  );
}
