import type { ReactNode } from 'react';

// The primary action in a form view, fixed at the bottom by the thumb on a phone (direction B).
// The spacer keeps the end of the form above the bar, and scroll-padding in index.css keeps a
// focused field above it. From md and up the bar is part of the flow.
export function BottomActions({ children }: { children: ReactNode }) {
  return (
    <>
      <div
        aria-hidden="true"
        className="h-[calc(--spacing(24)+env(safe-area-inset-bottom))] md:hidden"
      />
      <div
        data-bottom-actions
        className="fixed inset-x-0 bottom-0 z-10 border-t border-line bg-bg px-4 pt-3 pb-[calc(--spacing(3)+env(safe-area-inset-bottom))] md:static md:border-0 md:p-0"
      >
        {children}
      </div>
    </>
  );
}
