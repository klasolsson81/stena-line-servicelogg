import type { ReactNode } from 'react';

// The primary action of a view, fixed at the bottom by the thumb on a phone. The spacer keeps the
// end of the content above the bar, and scroll-padding in index.css keeps a focused field above
// it. From md and up the bar is part of the flow.
// The spacer is part of the bar unless the view puts it at the end of its content: the bar may stand before the
// list, but the room for it belongs after the last row.
export function BottomActions({
  children,
  spacer = true,
}: {
  children: ReactNode;
  spacer?: boolean;
}) {
  return (
    <>
      {spacer && <BottomActionsSpacer />}
      <div
        data-bottom-actions
        className="fixed inset-x-0 bottom-0 z-10 border-t border-line bg-surface px-4 pt-3 pb-[calc(--spacing(3)+env(safe-area-inset-bottom))] md:static md:border-0 md:bg-transparent md:p-0"
      >
        {children}
      </div>
    </>
  );
}

export function BottomActionsSpacer() {
  return (
    <div
      aria-hidden="true"
      data-dock-spacer
      className="h-[calc(var(--spacing-dock)+env(safe-area-inset-bottom))] md:hidden"
    />
  );
}
