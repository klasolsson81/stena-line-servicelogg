import type { UseQueryResult } from '@tanstack/react-query';
import { CircleAlert } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { ApiError } from '../lib/apiClient';
import { buttonClassName } from './button';

interface QueryStateProps<T> {
  query: UseQueryResult<T>;
  skeleton: ReactNode;
  isEmpty?: (data: NonNullable<T>) => boolean;
  empty?: ReactNode;
  children: (data: NonNullable<T>) => ReactNode;
}

// Data first, then the error, otherwise loading. Data that is already shown stays when a
// background refetch fails, and null (an empty answer such as 204) is shown as empty.
export function QueryState<T>({ query, skeleton, isEmpty, empty, children }: QueryStateProps<T>) {
  // TanStack Query clears the error when a refetch starts without data. The error is kept here
  // during Försök igen, so the error box and the focused button stay instead of the skeleton.
  const [retryingAfter, setRetryingAfter] = useState<Error | null>(null);
  const { data } = query;

  if (data !== undefined) {
    return data === null || isEmpty?.(data) ? empty : children(data);
  }

  const error = query.error ?? retryingAfter;
  if (error) {
    const retry = () => {
      setRetryingAfter(error);
      void query.refetch().finally(() => setRetryingAfter(null));
    };
    return <LoadError error={error} retrying={retryingAfter !== null} onRetry={retry} />;
  }

  return (
    <div role="status">
      <span className="sr-only">Laddar</span>
      {skeleton}
    </div>
  );
}

function LoadError({
  error,
  retrying,
  onRetry,
}: {
  error: Error;
  retrying: boolean;
  onRetry: () => void;
}) {
  return (
    <div
      role="alert"
      className="flex items-start gap-3 rounded border border-line-strong bg-surface p-4"
    >
      <CircleAlert aria-hidden="true" size={24} className="shrink-0 text-high" />
      <div className="flex flex-col items-start gap-3">
        <p>{error instanceof ApiError ? error.message : 'Något gick fel.'}</p>
        {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
        <button
          type="button"
          aria-disabled={retrying}
          className={`${buttonClassName('secondary')} aria-disabled:cursor-wait aria-disabled:opacity-50`}
          onClick={retrying ? undefined : onRetry}
        >
          {retrying ? 'Försöker igen' : 'Försök igen'}
        </button>
      </div>
    </div>
  );
}
