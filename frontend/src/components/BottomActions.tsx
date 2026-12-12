import type { ReactNode } from 'react';

interface BottomActionsProps {
  children: ReactNode;
  // A view that shows the bar before its content puts DockSpacer after the content instead.
  spacer?: boolean;
}

// The primary action of a view, fixed at the bottom by the thumb on a phone. The spacer keeps the
// end of the content above the bar, and scroll-padding in index.css keeps a focused field above
// it. From md and up the bar is part of the flow.
export function BottomActions({ children, spacer = true }: BottomActionsProps) {
  return (
    <>
      {spacer && <DockSpacer />}
      <div
        data-bottom-actions
        className="fixed inset-x-0 bottom-0 z-10 border-t border-line bg-surface px-4 pt-3 pb-[calc(--spacing(3)+env(safe-area-inset-bottom))] md:static md:border-0 md:bg-transparent md:p-0"
      >
        {children}
      </div>
    </>
  );
}

export function DockSpacer() {
  return (
    <div
      aria-hidden="true"
      data-dock-spacer
      className="h-[calc(var(--spacing-dock)+env(safe-area-inset-bottom))] md:hidden"
    />
  );
}
