import { useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { CircleCheck } from 'lucide-react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { MessageText } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { TextField } from '../components/TextField';
import { ApiError } from '../lib/apiClient';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import type { AssignRequest } from './assignProblem';
import { maxLengths, problemKey, type Problem } from './problem';
import { assigneeTexts as texts } from './texts';

// Who is responsible for the problem (US-2.4). Everyone who sees the problem sees the name. The shift
// leader gets a button that opens a small form, so the usual path through V-4 has no extra field. The
// mutation belongs to V-4, which also locks the view on a 404 and keeps one receipt at a time.
export function AssigneeSection({
  problem,
  canAssign,
  assign,
}: {
  problem: Problem;
  canAssign: boolean;
  assign: UseMutationResult<Problem, Error, AssignRequest>;
}) {
  const titleId = useId();
  const queryClient = useQueryClient();
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState('');
  const [missing, setMissing] = useState(false);
  const openButtonRef = useRef<HTMLButtonElement>(null);
  const fieldRef = useRef<HTMLInputElement>(null);
  const alertRef = useRef<HTMLDivElement>(null);
  const savedRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (assign.error) focusInView(alertRef.current);
  }, [assign.error]);

  // A 404 means that the problem has been closed or has left the unit since the view was opened.
  const gone = assign.error instanceof ApiError && assign.error.status === 404;
  const mayAssign = canAssign && problem.status === 'Open' && !gone;
  const fieldError =
    missing || rejectedFields(assign.error, { assigneeName: texts.missing }).assigneeName
      ? texts.missing
      : undefined;
  const message = missing
    ? texts.errors.invalidFields
    : apiErrorMessage(assign.error, texts.errors, {
        400: texts.errors.invalidFields,
        403: texts.errors.forbidden,
        404: texts.errors.notFound,
      });

  function open() {
    assign.reset();
    setName(problem.assigneeName ?? '');
    setMissing(false);
    setEditing(true);
  }

  // Both buttons are gone when the form closes, so the focus goes back to the one that opened it.
  useEffect(() => {
    if (editing) fieldRef.current?.focus();
  }, [editing]);

  function close() {
    setEditing(false);
    assign.reset();
    setMissing(false);
    requestAnimationFrame(() => openButtonRef.current?.focus());
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (assign.isPending) return;
    assign.reset();

    const assigneeName = name.trim();
    setMissing(!assigneeName);
    if (!assigneeName) {
      fieldRef.current?.focus();
      return;
    }

    assign.mutate(
      { id: problem.id, assigneeName },
      {
        onSuccess: (saved) => {
          queryClient.setQueryData(problemKey(saved.id), saved);
          setEditing(false);
          requestAnimationFrame(() => focusInView(savedRef.current));
        },
      },
    );
  }

  return (
    <section aria-labelledby={titleId} className="flex flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="min-w-0">
          <h2 id={titleId} className="text-lg font-bold">
            {texts.title}
          </h2>
          <p className="wrap-break-word">{problem.assigneeName ?? texts.none}</p>
        </div>
        {mayAssign && !editing && (
          <button
            ref={openButtonRef}
            type="button"
            onClick={open}
            className={buttonClassName('secondary')}
          >
            {problem.assigneeName ? texts.change : texts.assign}
          </button>
        )}
      </div>
      {assign.isSuccess && !editing && (
        <Notice ref={savedRef} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
          <p>
            <strong>{texts.saved(assign.data.assigneeName ?? '')}</strong>
          </p>
        </Notice>
      )}
      {message && (
        <Alert ref={alertRef}>
          <MessageText message={message} />
        </Alert>
      )}
      {mayAssign && editing && (
        <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-4">
          <TextField
            ref={fieldRef}
            label={texts.label}
            name="assigneeName"
            autoComplete="off"
            maxLength={maxLengths.assignee}
            placeholder={texts.placeholder}
            hint={texts.hint(maxLengths.assignee)}
            value={name}
            onChange={(event) => setName(event.target.value)}
            error={fieldError}
          />
          <div className="flex gap-3">
            <button type="button" onClick={close} className={buttonClassName('secondary')}>
              {texts.cancel}
            </button>
            <button
              type="submit"
              aria-disabled={assign.isPending}
              className={`${buttonClassName('secondary')} aria-disabled:cursor-wait`}
            >
              {assign.isPending ? texts.submitting : texts.submit}
            </button>
          </div>
        </form>
      )}
    </section>
  );
}
