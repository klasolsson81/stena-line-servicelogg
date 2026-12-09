import type { ReactNode, Ref } from 'react';

// Information beside the content, for example a hint or a confirmation. role="status" makes a screen
// reader read a confirmation without moving the focus. With a ref the view can move the focus to it.
export function Notice({
  icon,
  role,
  ref,
  children,
}: {
  icon: ReactNode;
  role?: 'status';
  ref?: Ref<HTMLDivElement>;
  children: ReactNode;
}) {
  return (
    <div
      ref={ref}
      role={role}
      tabIndex={ref ? -1 : undefined}
      className="flex items-start gap-3 rounded border border-line bg-surface p-4 outline-none"
    >
      <span className="shrink-0 text-text-muted">{icon}</span>
      <div className="flex flex-col gap-1">{children}</div>
    </div>
  );
}
