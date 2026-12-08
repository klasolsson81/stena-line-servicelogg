import type { UseQueryResult } from '@tanstack/react-query';
import { CircleAlert } from 'lucide-react';
import type { ReactNode } from 'react';
import { ApiError } from '../lib/apiClient';
import { buttonClassName } from './button';

interface QueryStateProps<T> {
  query: UseQueryResult<T>;
  skeleton: ReactNode;
  isEmpty?: (data: T) => boolean;
  empty?: ReactNode;
  children: (data: T) => ReactNode;
}

// Data first, then the error, otherwise loading. Data that is already shown stays when a
// background refetch fails.
export function QueryState<T>({ query, skeleton, isEmpty, empty, children }: QueryStateProps<T>) {
  if (query.data !== undefined) {
    return isEmpty?.(query.data) ? empty : children(query.data);
  }

  if (query.isError && !query.isFetching) {
    return <LoadError error={query.error} onRetry={() => void query.refetch()} />;
  }

  return (
    <div role="status">
      <span className="sr-only">Laddar</span>
      {skeleton}
    </div>
  );
}

function LoadError({ error, onRetry }: { error: Error; onRetry: () => void }) {
  return (
    <div
      role="alert"
      className="flex items-start gap-3 rounded border border-line-strong bg-surface p-4"
    >
      <CircleAlert aria-hidden="true" size={20} className="mt-0.5 shrink-0 text-high" />
      <div className="flex flex-col items-start gap-3">
        <p>{error instanceof ApiError ? error.message : 'Något gick fel.'}</p>
        <button type="button" className={buttonClassName('secondary')} onClick={onRetry}>
          Försök igen
        </button>
      </div>
    </div>
  );
}
