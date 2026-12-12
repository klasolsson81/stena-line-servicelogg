import { useState, type ReactNode } from 'react';
import { ApiError } from '../lib/apiClient';
import { Alert } from './Alert';
import { buttonClassName } from './button';
import { queryStateTexts as texts } from './texts';

// What QueryState reads of a query. A UseQueryResult fits, and so do several queries shown as one.
export interface Loadable<T> {
  data: T | undefined;
  error: Error | null;
  refetch: () => Promise<unknown>;
}

interface QueryStateProps<T> {
  query: Loadable<T>;
  skeleton: ReactNode;
  isEmpty?: (data: NonNullable<T>) => boolean;
  empty?: ReactNode;
  // The text for an API status, where the one from the client is not the right one for this view.
  errorTexts?: Partial<Record<number, string>>;
  children: (data: NonNullable<T>) => ReactNode;
}

// Data first, then the error, otherwise loading. Data that is already shown stays when a
// background refetch fails, and null (an empty answer such as 204) is shown as empty.
export function QueryState<T>({
  query,
  skeleton,
  isEmpty,
  empty,
  errorTexts,
  children,
}: QueryStateProps<T>) {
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
    return (
      <LoadError
        error={error}
        errorTexts={errorTexts}
        retrying={retryingAfter !== null}
        onRetry={retry}
      />
    );
  }

  return (
    <div role="status">
      <span className="sr-only">{texts.loading}</span>
      {skeleton}
    </div>
  );
}

function LoadError({
  error,
  errorTexts,
  retrying,
  onRetry,
}: {
  error: Error;
  errorTexts: QueryStateProps<unknown>['errorTexts'];
  retrying: boolean;
  onRetry: () => void;
}) {
  return (
    <Alert>
      <p>{messageFor(error, errorTexts)}</p>
      {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
      <button
        type="button"
        aria-disabled={retrying}
        className={`${buttonClassName('secondary')} aria-disabled:cursor-wait aria-disabled:opacity-50`}
        onClick={retrying ? undefined : onRetry}
      >
        {retrying ? texts.retrying : texts.retry}
      </button>
    </Alert>
  );
}

function messageFor(error: Error, errorTexts: QueryStateProps<unknown>['errorTexts']) {
  if (!(error instanceof ApiError)) return texts.failed;
  if (error.status === null) return error.message;
  if (error.status === 400) return errorTexts?.[400] ?? texts.rejected;
  return errorTexts?.[error.status] ?? error.message;
}
