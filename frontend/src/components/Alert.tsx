import { CircleAlert } from 'lucide-react';
import type { ReactNode, Ref } from 'react';

// An error that the user must see at once. role="alert" makes a screen reader read it out. With a ref
// the view can move the focus to it.
export function Alert({ ref, children }: { ref?: Ref<HTMLDivElement>; children: ReactNode }) {
  return (
    <div
      ref={ref}
      role="alert"
      tabIndex={ref ? -1 : undefined}
      className="flex items-start gap-3 rounded border border-line-strong bg-surface p-4 outline-none"
    >
      <CircleAlert aria-hidden="true" size={24} className="shrink-0 text-high" />
      <div className="flex min-w-0 flex-col items-start gap-3 wrap-break-word">{children}</div>
    </div>
  );
}
