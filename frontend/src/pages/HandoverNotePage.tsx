import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { RequiredNote } from '../components/Field';
import { MessageText } from '../components/MessageText';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { TextArea } from '../components/TextArea';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { createHandoverNote } from '../handover/handoverNoteApi';
import { latestHandoverNoteKey, maxLength, savedHandoverNoteKey } from '../handover/handoverNote';
import { HandoverNoteText } from '../handover/HandoverNoteText';
import { handoverNoteTexts as texts } from '../handover/texts';
import { useLatestHandoverNote } from '../handover/useLatestHandoverNote';
import { paths } from '../paths';

// V-6. From V-2 it takes 2 taps plus text: Skriv ny and Spara anteckning.
export function HandoverNotePage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const formId = useId();
  const create = useMutation({ mutationFn: createHandoverNote });
  const previous = useLatestHandoverNote();
  const [text, setText] = useState('');
  const [missing, setMissing] = useState(false);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const alertRef = useRef<HTMLDivElement>(null);
  const textRef = useRef<HTMLTextAreaElement>(null);

  // Focus moves to the heading when the view opens, so a screen reader says where the user is.
  useEffect(() => headingRef.current?.focus(), []);

  // The error box is at the top, far above the button in a phone, so an error from the API moves the
  // focus there. Otherwise the user would not see that the note was not saved, or might have been.
  useEffect(() => {
    if (create.error) focusInView(alertRef.current);
  }, [create.error]);

  const rejected = rejectedFields(create.error, { text: texts.required });
  const error = missing ? texts.required : rejected.text;
  const message = missing
    ? texts.errors.invalidFields
    : apiErrorMessage(create.error, texts.errors, {
        400: texts.errors.invalidFields,
        403: texts.errors.forbidden,
      });

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // A second tap while the first is being sent must not save a second note.
    if (create.isPending) return;
    create.reset();

    // A note of only spaces counts as empty, as in the API.
    const trimmed = text.trim();
    setMissing(!trimmed);
    if (!trimmed) {
      focusInView(textRef.current);
      return;
    }

    // mutate's own callbacks do not run if V-6 is gone when the answer comes, so a late answer neither
    // moves the user nor shows a confirmation, also not to the next user after Logga ut.
    create.mutate(
      { text: trimmed },
      {
        onSuccess: (saved) => {
          queryClient.setQueryData(latestHandoverNoteKey(), saved);
          queryClient.setQueryData(savedHandoverNoteKey, true);
          void navigate(paths.overview, { replace: true });
        },
      },
    );
  }

  // A form across a whole computer screen is hard to read, so V-6 keeps the width of a column.
  return (
    <div className="max-w-2xl">
      <Page title={texts.title} headingRef={headingRef}>
        {message && (
          <Alert ref={alertRef}>
            <MessageText message={message} />
          </Alert>
        )}
        <form id={formId} noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
          <TextArea
            ref={textRef}
            label={texts.label}
            name="text"
            required
            maxLength={maxLength}
            rows={6}
            hint={texts.hint}
            value={text}
            onChange={(event) => setText(event.target.value)}
            error={error}
          />
          <RequiredNote />
        </form>
        <QueryState query={previous} skeleton={<Skeleton className="h-16" />}>
          {(note) => (
            <section aria-labelledby="previous-note" className="flex flex-col gap-2">
              <h2 id="previous-note" className="text-lg font-bold">
                {texts.previous}
              </h2>
              <div className="flex flex-col gap-1 rounded border border-line bg-surface p-4">
                <HandoverNoteText note={note} />
              </div>
            </section>
          )}
        </QueryState>
        <BottomActions>
          {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
          <button
            type="submit"
            form={formId}
            aria-disabled={create.isPending}
            className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait md:w-auto`}
          >
            {create.isPending ? texts.submitting : texts.submit}
          </button>
        </BottomActions>
      </Page>
    </div>
  );
}
