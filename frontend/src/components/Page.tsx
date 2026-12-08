import type { ReactNode } from 'react';

export function Page({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="flex flex-col gap-4">
      <title>{`${title} – Servicelogg`}</title>
      <h1 className="text-xl leading-tight font-bold">{title}</h1>
      {children}
    </div>
  );
}
