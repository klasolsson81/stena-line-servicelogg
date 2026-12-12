import { Eye } from 'lucide-react';
import type { ReactNode } from 'react';
import { Notice } from './Notice';

// For the route manager's views, which only read (docs/05-design, Läsläge).
export function ReadOnlyNotice({ children }: { children: ReactNode }) {
  return (
    <Notice icon={<Eye aria-hidden="true" size={24} />}>
      <p>{children}</p>
    </Notice>
  );
}
