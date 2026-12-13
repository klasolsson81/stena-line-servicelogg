import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowRight, CircleCheck, Info } from 'lucide-react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { Link } from 'react-router';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { RequiredNote } from '../components/Field';
import { MessageText } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { TextArea } from '../components/TextArea';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { formatDateTime, formatTime } from '../lib/time';
import {
  maxLength,
  shipDeparturesKey,
  type PassengerMessage,
  type ShipDeparture,
} from '../messages/passengerMessage';
import {
  createPassengerMessage,
  fetchShipDepartures,
  hidePassengerMessage,
  updatePassengerMessage,
} from '../messages/passengerMessagesApi';
import { passengerMessagesTexts as texts } from '../messages/texts';
import { paths } from '../paths';

// V-9. From V-2 it takes 2 taps plus text: Meddelanden in the menu and Publicera.
export function PassengerMessagesPage() {
  const departures = useQuery({
    queryKey: shipDeparturesKey,
    queryFn: ({ signal }) => fetchShipDepartures(signal),
  });
  const headingRef = useRef<HTMLHeadingElement>(null);

  // Focus moves to the heading when the view opens, so a screen reader says where the user is.
  useEffect(() => headingRef.current?.focus(), []);

  // A form across a whole computer screen is hard to read, so V-9 keeps the width of a column.
  return (
    <div className="max-w-2xl">
      <Page title={texts.title} headingRef={headingRef}>
        <QueryState query={departures} skeleton={<MessagesSkeleton />}>
          {(list) => {
            const current = list.find((departure) => departure.isCurrent);
            return current ? (
              <CurrentDepartureMessages departure={current} />
            ) : (
              <p className="text-text-muted">{texts.noCurrentDeparture}</p>
            );
          }}
        </QueryState>
      </Page>
    </div>
  );
}

// Messages are written only on the ship's current departure, which the API checks too (409).
function CurrentDepartureMessages({ departure }: { departure: ShipDeparture }) {
  const queryClient = useQueryClient();
  const formId = useId();
  const [text, setText] = useState('');
  const [editing, setEditing] = useState<PassengerMessage | null>(null);
  const [missing, setMissing] = useState(false);
  const [done, setDone] = useState<string | null>(null);
  const alertRef = useRef<HTMLDivElement>(null);
  const doneRef = useRef<HTMLDivElement>(null);
  const textRef = useRef<HTMLTextAreaElement>(null);

  // Also after a failure: a 409 means that the ship has a new current departure, a 404 that the message is gone, and
  // after a timeout the message may have been saved. A reload would log the user out, since the token is in memory.
  const refresh = () => queryClient.invalidateQueries({ queryKey: shipDeparturesKey });
  const save = useMutation({
    mutationFn: ({ message, text }: { message: PassengerMessage | null; text: string }) =>
      message ? updatePassengerMessage(message, text) : createPassengerMessage(departure.id, text),
    onSettled: refresh,
  });
  const hide = useMutation({ mutationFn: hidePassengerMessage, onSettled: refresh });

  const failed = save.error ?? hide.error;
  // The error box is above the form, so an error from the API moves the focus there.
  useEffect(() => {
    if (failed) focusInView(alertRef.current);
  }, [failed]);
  // The confirmation takes the focus too, since the button that was tapped may be gone, as after Dölj.
  useEffect(() => {
    if (done) focusInView(doneRef.current);
  }, [done]);

  // The API trims the text before it counts, so the counter does too.
  const length = text.trim().length;
  const over = length - maxLength;
  const rejected = rejectedFields(save.error, { text: texts.required });
  // Too long goes first: the text is no longer missing once the user has written something.
  const fieldError = over > 0 ? texts.over(over) : missing ? texts.required : rejected.text;
  const message = missing
    ? texts.errors.invalidFields
    : apiErrorMessage(failed, texts.errors, {
        400: texts.errors.invalidFields,
        403: texts.errors.forbidden,
        404: texts.errors.notFound,
        409: texts.errors.notCurrent,
      });
  const visible = departure.messages.filter((m) => !m.isHidden);

  function startEditing(message: PassengerMessage) {
    resetErrors();
    setEditing(message);
    setText(message.text);
    focusInView(textRef.current);
  }

  function stopEditing() {
    resetErrors();
    setEditing(null);
    setText('');
  }

  // The button is gone after the tap, so the focus goes back to the field.
  function cancelEditing() {
    stopEditing();
    focusInView(textRef.current);
  }

  function resetErrors() {
    save.reset();
    hide.reset();
    setMissing(false);
    setDone(null);
  }

  // An earlier error no longer fits once the text changes.
  function changeText(value: string) {
    setText(value);
    setMissing(false);
    setDone(null);
    if (save.error) save.reset();
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // A second tap while the first is being sent must not publish the message twice.
    if (save.isPending) return;
    resetErrors();

    const trimmed = text.trim();
    setMissing(!trimmed);
    if (!trimmed || trimmed.length > maxLength) {
      focusInView(textRef.current);
      return;
    }

    save.mutate(
      { message: editing, text: trimmed },
      {
        onSuccess: () => {
          setDone(editing ? texts.editedDone : texts.publishedDone);
          setEditing(null);
          setText('');
        },
      },
    );
  }

  const pendingLabel = editing ? texts.saving : texts.publishing;
  const submitLabel = editing ? texts.saveEdit : texts.publish;

  return (
    <div className="flex flex-col gap-6">
      <DepartureLine departure={departure} />
      <Notice icon={<Info aria-hidden="true" size={24} />}>
        <p>
          {texts.publicNotice}{' '}
          <Link to={paths.publicDeparture(String(departure.id))}>{texts.viewPublic}</Link>
        </p>
      </Notice>
      {done && (
        <Notice ref={doneRef} role="status" icon={<CircleCheck aria-hidden="true" size={24} />}>
          <p>{done}</p>
        </Notice>
      )}
      {message && (
        <Alert ref={alertRef}>
          <MessageText message={message} />
        </Alert>
      )}
      <form id={formId} noValidate onSubmit={handleSubmit} className="flex flex-col gap-4">
        <TextArea
          ref={textRef}
          label={editing ? texts.editLabel : texts.newLabel}
          name="text"
          required
          hint={texts.left(Math.max(0, -over))}
          value={text}
          onChange={(event) => changeText(event.target.value)}
          error={fieldError}
          liveError
        />
        <RequiredNote />
        <div className="flex flex-col gap-3 md:flex-row">
          {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
          <button
            type="submit"
            aria-disabled={save.isPending}
            className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait md:w-auto`}
          >
            {save.isPending ? pendingLabel : submitLabel}
          </button>
          {editing && (
            <button
              type="button"
              onClick={cancelEditing}
              className={`${buttonClassName()} w-full md:w-auto`}
            >
              {texts.cancelEdit}
            </button>
          )}
        </div>
      </form>
      <section aria-labelledby={`${formId}-published`} className="flex flex-col gap-3">
        <h2 id={`${formId}-published`} className="text-lg font-bold">
          {texts.published(visible.length)}
        </h2>
        {visible.length ? (
          <ul className="flex flex-col gap-3">
            {visible.map((m) => (
              <MessageItem
                key={m.id}
                message={m}
                hiding={hide.isPending && hide.variables.id === m.id}
                onEdit={() => startEditing(m)}
                onHide={() => {
                  resetErrors();
                  if (editing?.id === m.id) stopEditing();
                  hide.mutate(m, { onSuccess: () => setDone(texts.hiddenDone) });
                }}
              />
            ))}
          </ul>
        ) : (
          <p className="text-text-muted">{texts.empty}</p>
        )}
      </section>
    </div>
  );
}

function DepartureLine({ departure }: { departure: ShipDeparture }) {
  return (
    <p className="inline-flex flex-wrap items-center gap-x-2 text-text-muted">
      {texts.departure(formatDateTime(departure.departsAt), departure.from)}{' '}
      <ArrowRight aria-hidden="true" size={18} /> <span className="sr-only">{texts.to}</span>{' '}
      {departure.to}
    </p>
  );
}

function MessageItem({
  message,
  hiding,
  onEdit,
  onHide,
}: {
  message: PassengerMessage;
  hiding: boolean;
  onEdit: () => void;
  onHide: () => void;
}) {
  const textId = useId();
  const changed = message.changedAt
    ? { at: formatTime(message.changedAt), by: message.changedByName }
    : null;
  return (
    <li className="flex flex-col gap-3 rounded border border-line bg-surface p-4">
      {/* Plain text in React, never HTML, so a message with markup is shown as it was written (MB-5). */}
      <p id={textId} className="wrap-break-word whitespace-pre-line">
        {message.text}
      </p>
      <p className="text-sm text-text-muted">
        {texts.meta({ at: formatTime(message.createdAt), by: message.authorName }, changed)}
      </p>
      <div className="flex flex-wrap gap-3">
        <button
          type="button"
          aria-describedby={textId}
          onClick={onEdit}
          className={buttonClassName('secondary', 'small')}
        >
          {texts.edit}
        </button>
        <button
          type="button"
          aria-describedby={textId}
          aria-disabled={hiding}
          onClick={hiding ? undefined : onHide}
          className={`${buttonClassName('secondary', 'small')} aria-disabled:cursor-wait`}
        >
          {hiding ? texts.hiding : texts.hide}
        </button>
      </div>
    </li>
  );
}

function MessagesSkeleton() {
  return (
    <div className="flex flex-col gap-4">
      <Skeleton className="h-6 w-64" />
      <Skeleton className="h-36" />
      <Skeleton className="h-24" />
    </div>
  );
}
