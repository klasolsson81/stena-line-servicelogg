import type { ReactNode, Ref } from 'react';

interface PageProps {
  title: string;
  // For a view that moves focus to its heading, so a screen reader says where the user is.
  headingRef?: Ref<HTMLHeadingElement>;
  children?: ReactNode;
}

export function Page({ title, headingRef, children }: PageProps) {
  return (
    <div className="flex flex-col gap-4">
      <title>{`${title} – Servicelogg`}</title>
      <h1
        ref={headingRef}
        tabIndex={headingRef ? -1 : undefined}
        className="text-xl leading-tight font-bold outline-none"
      >
        {title}
      </h1>
      {children}
    </div>
  );
}
