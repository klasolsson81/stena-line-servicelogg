import { CircleCheck } from 'lucide-react';
import { useEffect, useId, useRef } from 'react';
import { Link } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { buttonClassName } from '../components/button';
import { Notice } from '../components/Notice';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { paths } from '../paths';
import type { UnitRef } from '../units/units';
import { HandoverNoteText } from './HandoverNoteText';
import { handoverCardTexts as texts } from './texts';
import { useLatestHandoverNote } from './useLatestHandoverNote';
import { useSavedHandoverNote } from './useSavedHandoverNote';

// The latest handover note on top of V-2 (AK-2.2.2, AK-2.2.3). Without a unit it is the user's own, which the
// API reads from the token. The route manager passes the unit that was chosen. When the list below fails too, the
// card gives one line and no button of its own, since Försök igen in the list is then the one way to try again.
export function HandoverCard({
  unit,
  listFailed = false,
}: {
  unit?: UnitRef;
  listFailed?: boolean;
}) {
  const { role } = useSignedInSession();
  const headingId = useId();
  const latest = useLatestHandoverNote(unit);
  const saved = useSavedHandoverNote();
  const failed = latest.data === undefined && latest.error !== null;

  return (
    <>
      {saved && <SavedNoteNotice />}
      <section
        aria-labelledby={headingId}
        className={`flex flex-col gap-3 ${failed ? '' : 'rounded border border-line bg-surface p-4'}`}
      >
        <div className="flex items-center justify-between gap-3">
          <h2 id={headingId} className="text-lg font-bold">
            {texts.title}
          </h2>
          {can(role, 'writeHandoverNote') && (
            <Link
              to={paths.newHandoverNote}
              className={`${buttonClassName('secondary')} shrink-0 whitespace-nowrap`}
            >
              {texts.write}
            </Link>
          )}
        </div>
        {failed && listFailed ? (
          <p className="text-text-muted">{texts.unavailable}</p>
        ) : (
          <QueryState
            query={latest}
            skeleton={<Skeleton className="h-16" />}
            empty={<p className="text-text-muted">{texts.empty}</p>}
          >
            {(note) => <HandoverNoteText note={note} />}
          </QueryState>
        )}
      </section>
    </>
  );
}

// The focus moves to the confirmation, since the button that saved is gone, and a screen reader then reads it.
function SavedNoteNotice() {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => ref.current?.focus(), []);
  return (
    <Notice ref={ref} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
      <p>
        <strong>{texts.saved}</strong>
      </p>
    </Notice>
  );
}
