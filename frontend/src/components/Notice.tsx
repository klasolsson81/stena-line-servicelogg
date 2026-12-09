import type { ReactNode } from 'react';

// Information beside the content, for example a hint or a confirmation. role="status" makes a screen
// reader read a confirmation without moving the focus.
export function Notice({
  icon,
  role,
  id,
  children,
}: {
  icon: ReactNode;
  role?: 'status';
  id?: string;
  children: ReactNode;
}) {
  return (
    <div
      role={role}
      id={id}
      className="flex items-start gap-3 rounded border border-line bg-surface p-4"
    >
      <span className="shrink-0 text-text-muted">{icon}</span>
      <div className="flex flex-col gap-1">{children}</div>
    </div>
  );
}
