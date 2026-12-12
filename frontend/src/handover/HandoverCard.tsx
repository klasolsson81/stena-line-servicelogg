import { CircleCheck } from 'lucide-react';
import { useEffect, useId, useRef } from 'react';
import { Link, useLocation } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { buttonClassName } from '../components/button';
import { Notice } from '../components/Notice';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { paths } from '../paths';
import type { ChosenUnit, SavedHandoverNoteState } from './handoverNote';
import { HandoverNoteText } from './HandoverNoteText';
import { handoverCardTexts as texts } from './texts';
import { useLatestHandoverNote } from './useLatestHandoverNote';

// The latest handover note on top of V-2 (AK-2.2.2, AK-2.2.3). Without a unit it is the user's own, which the
// API reads from the token. The route manager passes the unit that was chosen.
export function HandoverCard({ unit }: { unit?: ChosenUnit }) {
  const { role } = useSignedInSession();
  const headingId = useId();
  const latest = useLatestHandoverNote(unit);
  const saved = (useLocation().state as Partial<SavedHandoverNoteState> | null)?.savedHandoverNote;

  return (
    <>
      {saved && <SavedNoteNotice />}
      <section
        aria-labelledby={headingId}
        className="flex flex-col gap-3 rounded border border-line bg-surface p-4"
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
        <QueryState
          query={latest}
          skeleton={<Skeleton className="h-16" />}
          empty={<p className="text-text-muted">{texts.empty}</p>}
        >
          {(note) => <HandoverNoteText note={note} />}
        </QueryState>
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
