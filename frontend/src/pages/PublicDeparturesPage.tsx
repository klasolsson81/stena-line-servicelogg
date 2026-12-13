import { useQuery } from '@tanstack/react-query';
import { useEffect, useRef } from 'react';
import { ArrowRight } from 'lucide-react';
import { Link, useParams } from 'react-router';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import {
  publicDepartureKey,
  publicDeparturesKey,
  type PublicDeparture,
  type PublicDepartureDetail,
} from '../departures/publicDeparture';
import { fetchPublicDeparture, fetchPublicDepartures } from '../departures/publicDeparturesApi';
import { publicDepartureTexts as texts } from '../departures/texts';
import { ApiError } from '../lib/apiClient';
import { formatDay, formatTime } from '../lib/time';
import { paths } from '../paths';

// V-10, open without an account (UC-6). The departure in the address is the one the visitor has chosen, so
// a link to a departure can be shared and Back goes to the one before.
export function PublicDeparturesPage() {
  const { departureId } = useParams();
  const departures = useQuery({
    queryKey: publicDeparturesKey,
    queryFn: ({ signal }) => fetchPublicDepartures(signal),
  });
  const detail = useQuery({
    queryKey: publicDepartureKey(departureId ?? ''),
    queryFn: ({ signal }) => fetchPublicDeparture(departureId!, signal),
    enabled: departureId !== undefined,
    // A departure that does not exist will not appear if asked again, and over the limit for calls (#57) a new call
    // fails too until the window has passed.
    retry: (count, error) => !isNotFound(error) && !isTooManyRequests(error) && count < 2,
  });
  const notFound = isNotFound(detail.error);

  return (
    <main id="main" className="mx-auto flex w-full max-w-2xl flex-col gap-6 px-4 py-8 md:py-12">
      <Page title={texts.title}>
        <p className="text-text-muted">{texts.route}</p>
        {notFound ? (
          <Alert>
            <div className="flex flex-col items-start gap-3">
              <strong>{texts.notFound}</strong>
              <Link to={paths.publicDepartures} className={buttonClassName('secondary')}>
                {texts.toToday}
              </Link>
            </div>
          </Alert>
        ) : (
          <>
            {/* The chosen departure's messages come first, so a phone does not have to scroll past the day. */}
            {departureId === undefined ? (
              <p className="text-text-muted">{texts.choose}</p>
            ) : (
              <QueryState query={detail} skeleton={<Skeleton className="h-32" />}>
                {/* A new key for each departure mounts Messages again, also for one that is already
                    fetched and shown at once, so the focus moves each time. */}
                {(departure) => <Messages key={departure.id} departure={departure} />}
              </QueryState>
            )}
            <QueryState query={departures} skeleton={<Skeleton className="h-40" />}>
              {(list) => <DepartureList departures={list} selectedId={departureId} />}
            </QueryState>
          </>
        )}
        <p className="text-sm text-text-muted">{texts.questions}</p>
      </Page>
    </main>
  );
}

function isNotFound(error: Error | null): boolean {
  return error instanceof ApiError && (error.status === 404 || error.status === 400);
}

function isTooManyRequests(error: Error | null): boolean {
  return error instanceof ApiError && error.status === 429;
}

function DepartureList({
  departures,
  selectedId,
}: {
  departures: PublicDeparture[];
  selectedId: string | undefined;
}) {
  if (!departures.length) return <p className="text-text-muted">{texts.noDepartures}</p>;
  return (
    <section className="flex flex-col gap-3">
      <h2 id="departures-today" className="text-lg font-bold">
        {texts.chooseToday(formatDay(new Date()))}
      </h2>
      <ul aria-labelledby="departures-today" className="flex flex-col gap-2">
        {departures.map((departure) => {
          const selected = String(departure.id) === selectedId;
          return (
            <li key={departure.id}>
              <Link
                to={paths.publicDeparture(String(departure.id))}
                aria-current={selected ? 'true' : undefined}
                className={`flex min-h-tap flex-wrap items-center gap-x-4 gap-y-1 rounded border px-4 py-3 text-text no-underline hover:bg-bg ${
                  selected ? 'border-accent bg-accent-subtle' : 'border-line bg-surface'
                }`}
              >
                <strong className="text-lg">{formatTime(departure.departsAt)}</strong>
                <span className="inline-flex flex-wrap items-center gap-x-2">
                  <Terminals departure={departure} />
                </span>
                <span className="text-sm text-text-muted">{departure.shipName}</span>
              </Link>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

// The arrow is only seen. A screen reader reads "till" between the terminals.
function Terminals({ departure }: { departure: PublicDeparture }) {
  return (
    <>
      {departure.from} <ArrowRight aria-hidden="true" size={18} />{' '}
      <span className="sr-only">{texts.to}</span> {departure.to}
    </>
  );
}

// Focus moves to the heading when a departure is chosen, so a visitor who chose from further down the page
// is taken to its messages and a screen reader says which departure they belong to.
function Messages({ departure }: { departure: PublicDepartureDetail }) {
  const headingRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => headingRef.current?.focus(), []);
  return (
    <section aria-labelledby="departure-messages" className="flex flex-col gap-3">
      <div>
        <h2
          id="departure-messages"
          ref={headingRef}
          tabIndex={-1}
          className="text-lg font-bold outline-none"
        >
          {texts.messagesTitle}
        </h2>
        <p className="inline-flex flex-wrap items-center gap-x-2 text-text-muted">
          {formatTime(departure.departsAt)} <Terminals departure={departure} /> ·{' '}
          {departure.shipName}
        </p>
      </div>
      {departure.messages.length ? (
        <ul className="flex flex-col gap-3">
          {departure.messages.map((message, index) => (
            <li
              key={`${message.publishedAt}-${index}`}
              className="flex flex-col gap-1 rounded border border-line bg-surface p-4"
            >
              {/* Plain text in React, never HTML, so a message with markup is shown as it was written and
                  no script in it runs (MB-5.2). */}
              <p className="wrap-break-word whitespace-pre-line">{message.text}</p>
              <p className="text-sm text-text-muted">
                {texts.published(formatTime(message.publishedAt))}
              </p>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-text-muted">{texts.empty}</p>
      )}
    </section>
  );
}
