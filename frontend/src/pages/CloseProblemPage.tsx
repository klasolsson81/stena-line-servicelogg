import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Info } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { ChoiceGroup, type Choice } from '../components/ChoiceGroup';
import { RequiredNote } from '../components/Field';
import { MessageText } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Severity } from '../components/Severity';
import { Skeleton } from '../components/Skeleton';
import { TextArea } from '../components/TextArea';
import { ApiError } from '../lib/apiClient';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import { closeProblem, type ProblemClosing } from '../problems/closeProblem';
import { fetchProblem } from '../problems/fetchProblem';
import { openProblemsKey } from '../problems/openProblems';
import { maxLengths, problemKey, type Problem } from '../problems/problem';
import { ProblemNotFound } from '../problems/ProblemNotFound';
import {
  categoryLabels,
  closeProblemTexts as texts,
  problemPageTexts,
  statusLabels,
} from '../problems/texts';
import type { SavedProblemState } from '../problems/useSavedProblem';

type ClosingStatus = ProblemClosing['status'];

// V-5, for the shift leader. Åtgärdad is chosen from the start, so from V-2 it takes 3 taps plus the
// note: the problem, Stäng problem in V-4 and Stäng problem here.
export function CloseProblemPage() {
  const { id = '' } = useParams();
  const query = useQuery({
    queryKey: problemKey(id),
    queryFn: ({ signal }) => fetchProblem(id, signal),
  });
  const headingRef = useRef<HTMLHeadingElement>(null);

  // Focus moves to the heading when the view opens, so a screen reader says where the user is.
  useEffect(() => headingRef.current?.focus(), []);

  const notFound = query.error instanceof ApiError && query.error.status === 404;

  return (
    <div className="max-w-2xl">
      <Page title={texts.title} headingRef={headingRef}>
        {notFound ? (
          <ProblemNotFound />
        ) : (
          <QueryState query={query} skeleton={<CloseSkeleton />}>
            {(problem) => <CloseForm key={problem.id} problem={problem} />}
          </QueryState>
        )}
      </Page>
    </div>
  );
}

function CloseForm({ problem }: { problem: Problem }) {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const close = useMutation({ mutationFn: closeProblem });
  const [status, setStatus] = useState<ClosingStatus>('Fixed');
  const [note, setNote] = useState('');
  const [noteMissing, setNoteMissing] = useState(false);
  const alertRef = useRef<HTMLDivElement>(null);
  const noteRef = useRef<HTMLTextAreaElement>(null);

  // The error box is at the top, far above the button in a phone, so an error moves the focus there.
  useEffect(() => {
    if (close.error) focusInView(alertRef.current);
  }, [close.error]);

  const rejected = rejectedFields(close.error, { closingNote: texts.noteMissing });
  const noteError = noteMissing ? texts.noteMissing : rejected.closingNote;
  // A 404 means that the problem has been closed or has left the unit since V-5 was opened. Trying
  // again gives the same answer, so the form is locked and leads to the overview, as in V-4.
  const gone = close.error instanceof ApiError && close.error.status === 404;
  const message = noteMissing
    ? null
    : apiErrorMessage(close.error, texts.errors, {
        400: texts.errors.invalidFields,
        403: texts.errors.forbidden,
        404: texts.errors.notFound,
        409: texts.errors.noOngoingDeparture,
      });
  const choices: Choice<ClosingStatus>[] = (['Fixed', 'CannotBeFixedOnboard'] as const).map(
    (value) => ({ value, label: statusLabels[value], hint: texts.hints[value][problem.unitType] }),
  );

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // A second tap while the first is being sent must not send the closing again.
    if (close.isPending || gone) return;
    close.reset();

    const closingNote = note.trim();
    setNoteMissing(!closingNote);
    if (!closingNote) {
      focusInView(noteRef.current);
      return;
    }

    // mutate's own callbacks do not run if V-5 is gone when the answer comes, so a late answer does
    // not move the user.
    close.mutate(
      { id: problem.id, closing: { status, closingNote } },
      {
        // The overview shows the receipt from the cache, as after V-3, and fetches its list again
        // without the closed problem. Back then leads to V-4, which shows that the problem was not
        // found, as for any problem that is not open (MB-1.1).
        onSuccess: (closed) => {
          queryClient.setQueryData(problemKey(closed.id), closed);
          void queryClient.resetQueries({ queryKey: openProblemsKey });
          void navigate(paths.overview, {
            replace: true,
            state: { savedProblemId: closed.id } satisfies SavedProblemState,
          });
        },
      },
    );
  }

  return (
    <>
      <div className="flex flex-col gap-2 rounded border border-line bg-surface p-4 wrap-break-word">
        <p className="flex items-start gap-2">
          <span className="flex h-lh shrink-0 items-center">
            <Severity severity={problem.severity} />
          </span>{' '}
          <strong className="min-w-0">{problem.location}</strong>
        </p>
        <p>{problem.description}</p>
        <p className="text-sm text-text-muted">
          {texts.reported(
            categoryLabels[problem.category],
            formatDateTime(problem.createdAt),
            problem.createdByName,
          )}
        </p>
      </div>
      {message && (
        <Alert ref={alertRef}>
          <MessageText message={message} />
        </Alert>
      )}
      <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
        <fieldset disabled={gone} className="flex min-w-0 flex-col gap-6">
          <ChoiceGroup
            legend={texts.status}
            name="status"
            choices={choices}
            value={status}
            onChange={setStatus}
            layout="list"
          />
          <TextArea
            ref={noteRef}
            label={texts.note}
            hint={texts.noteHint}
            error={noteError}
            required
            maxLength={maxLengths.closingNote}
            value={note}
            onChange={(event) => setNote(event.target.value)}
          />
        </fieldset>
        {!gone && <RequiredNote />}
        {gone ? (
          <Link to={paths.overview} className={`${buttonClassName('secondary')} w-full md:w-auto`}>
            {problemPageTexts.toOverview}
          </Link>
        ) : (
          <>
            <Notice icon={<Info aria-hidden="true" size={24} />}>
              <p>{texts.archived}</p>
            </Notice>
            {/* The bar at the bottom of a phone has room for one button, so Avbryt ends the content
            there. From md and up it stands after Stäng problem. */}
            <div className="flex flex-col-reverse gap-3 md:flex-row">
              <BottomActions>
                {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
                <button
                  type="submit"
                  aria-disabled={close.isPending}
                  className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait md:w-auto`}
                >
                  {close.isPending ? texts.submitting : texts.submit}
                </button>
              </BottomActions>
              <Link
                to={paths.problem(problem.id)}
                className={`${buttonClassName('secondary')} w-full md:w-auto`}
              >
                {texts.cancel}
              </Link>
            </div>
          </>
        )}
      </form>
    </>
  );
}

function CloseSkeleton() {
  return (
    <div className="flex flex-col gap-6">
      <Skeleton className="h-28" />
      <Skeleton className="h-36" />
      <Skeleton className="h-28" />
    </div>
  );
}
