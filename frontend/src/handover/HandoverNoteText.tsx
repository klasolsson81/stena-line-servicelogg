import { formatDateTime } from '../lib/time';
import type { HandoverNote } from './handoverNote';
import { handoverCardTexts as texts } from './texts';

// The note as the overview and V-6 show it. A line break that the shift leader wrote is kept.
export function HandoverNoteText({ note }: { note: HandoverNote }) {
  return (
    <>
      <p className="wrap-break-word whitespace-pre-line">{note.text}</p>
      <p className="text-sm text-text-muted">
        {texts.by(note.authorName, formatDateTime(note.createdAt))}
      </p>
    </>
  );
}
