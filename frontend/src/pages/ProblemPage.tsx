import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CircleCheck, Info } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession, type Role } from '../auth/session';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { RequiredNote } from '../components/Field';
import { MessageText } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { Skeleton } from '../components/Skeleton';
import { ApiError } from '../lib/apiClient';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { formatDateTime } from '../lib/time';
import { paths } from '../paths';
import { fetchProblem } from '../problems/fetchProblem';
import { problemKey, type Problem } from '../problems/problem';
import { assignProblem } from '../problems/assignProblem';
import { AssigneeSection } from '../problems/AssigneeSection';
import { ProblemNotFound } from '../problems/ProblemNotFound';
import { ProblemFieldset } from '../problems/ProblemFieldset';
import {
  answersOf,
  checkAnswers,
  focusFirstMissing,
  useProblemFieldRefs,
  type ProblemAnswers,
  type ProblemFieldErrors,
} from '../problems/problemForm';
import { problemFormTexts, problemPageTexts as texts, statusLabels } from '../problems/texts';
import { updateProblem } from '../problems/updateProblem';

// V-4. The problem in the form of V-3, which the user may change when the API says so (canEdit), and
// otherwise reads (AK-1.3.4). From V-2 a correction takes 2 taps plus the change: the problem and
// Spara ändringar.
export function ProblemPage() {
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
          <QueryState query={query} skeleton={<ProblemSkeleton />}>
            {(problem) => <ProblemEditor key={problem.id} problem={problem} />}
          </QueryState>
        )}
      </Page>
    </div>
  );
}

function ProblemEditor({ problem }: { problem: Problem }) {
  const { role } = useSignedInSession();
  const queryClient = useQueryClient();
  const update = useMutation({ mutationFn: updateProblem });
  const assign = useMutation({
    mutationFn: assignProblem,
    // One receipt at a time: the one for the assignee goes when the form is saved, and the other way round.
    onSuccess: () => update.reset(),
    // A 404 means that the problem was closed or left the unit. A new read locks the view, as for a 404
    // when the form is saved.
    onError: (error) => {
      if (error instanceof ApiError && error.status === 404) {
        void queryClient.invalidateQueries({ queryKey: problemKey(problem.id) });
      }
    },
  });
  const [answers, setAnswers] = useState<ProblemAnswers>(() => answersOf(problem));
  const [missing, setMissing] = useState<ProblemFieldErrors>({});
  const alertRef = useRef<HTMLDivElement>(null);
  const savedRef = useRef<HTMLDivElement>(null);
  const fieldRefs = useProblemFieldRefs();

  // The answer is at the top, far above the button in a phone, so it gets the focus.
  useEffect(() => {
    if (update.error) focusInView(alertRef.current);
  }, [update.error]);
  useEffect(() => {
    if (update.isSuccess) focusInView(savedRef.current);
  }, [update.isSuccess]);

  const fieldErrors: ProblemFieldErrors = {
    ...rejectedFields(update.error, problemFormTexts.required),
    ...missing,
  };
  const message =
    Object.keys(missing).length > 0
      ? texts.errors.invalidFields
      : apiErrorMessage(update.error, texts.errors, {
          400: texts.errors.invalidFields,
          403: texts.errors.forbidden,
          404: texts.errors.notFound,
        });
  const departure = problem.reportedDeparture;
  // A 404 when saving means that the problem has been closed or has left the unit since the view was
  // opened. The view stays, with the message, instead of turning into the one for a problem not found.
  const gone = update.error instanceof ApiError && update.error.status === 404;
  const editable = problem.canEdit && !gone;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (update.isPending || !editable) return;
    update.reset();
    assign.reset();

    const { fields, missing: nowMissing } = checkAnswers(answers);
    setMissing(nowMissing);
    focusFirstMissing(fieldRefs, nowMissing);
    if (!fields) return;

    update.mutate(
      { id: problem.id, fields },
      {
        // The form shows what was saved, the texts without the spaces around them.
        onSuccess: (saved) => {
          queryClient.setQueryData(problemKey(saved.id), saved);
          setAnswers(answersOf(saved));
        },
        // The shift may have ended since the view was opened. A new read shows what the user may do
        // now. Other errors change nothing on the server, so the problem is not read again.
        onError: (error) => {
          if (error instanceof ApiError && error.status === 403) {
            void queryClient.invalidateQueries({ queryKey: problemKey(problem.id) });
          }
        },
      },
    );
  }

  return (
    <>
      <p className="text-text-muted">
        {texts.logged(
          formatDateTime(problem.createdAt),
          problem.createdByName,
          problem.unitName,
          departure
            ? { time: formatDateTime(departure.departsAt), from: departure.from, to: departure.to }
            : undefined,
        )}
      </p>
      {update.isSuccess && (
        <Notice ref={savedRef} icon={<CircleCheck aria-hidden="true" size={24} />} role="status">
          <p>
            <strong>{texts.saved}</strong>
          </p>
        </Notice>
      )}
      {message && (
        <Alert ref={alertRef}>
          <MessageText message={message} />
        </Alert>
      )}
      {!gone && <Permission problem={problem} role={role} />}
      {!gone && problem.status === 'Open' && can(role, 'closeProblem') && (
        <Link
          to={paths.closeProblem(problem.id)}
          className={`${buttonClassName('secondary')} w-full md:w-auto md:self-start`}
        >
          {texts.close}
        </Link>
      )}
      {!gone && (
        <AssigneeSection problem={problem} canAssign={can(role, 'assignProblem')} assign={assign} />
      )}
      <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
        {/* A locked form shows the problem as the server has it, never a draft that was not saved. */}
        <ProblemFieldset
          answers={editable ? answers : answersOf(problem)}
          onChange={(next) => {
            setAnswers(next);
            // The receipt is about what was saved, so it goes when the user changes something again.
            if (update.isSuccess) update.reset();
          }}
          errors={editable ? fieldErrors : {}}
          {...fieldRefs}
          readOnly={!editable}
        />
        {editable && <RequiredNote />}
        {editable && (
          <BottomActions>
            {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
            <button
              type="submit"
              aria-disabled={update.isPending}
              className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait md:w-auto`}
            >
              {update.isPending ? texts.submitting : texts.submit}
            </button>
          </BottomActions>
        )}
      </form>
    </>
  );
}

// What the user may do with the problem. The API decides with canEdit, and the text says why.
function Permission({ problem, role }: { problem: Problem; role: Role }) {
  if (problem.canEdit) {
    return (
      <p className="text-text-muted">
        {role === 'Skiftledare' ? texts.mayEdit.shiftLeader : texts.mayEdit[problem.unitType]}
      </p>
    );
  }

  const message =
    problem.status !== 'Open'
      ? texts.closed(statusLabels[problem.status], problem.closingNote)
      : role === 'Personal'
        ? texts.onlyShiftLeader[problem.unitType]
        : texts.readOnly;
  return (
    <Notice icon={<Info aria-hidden="true" size={24} />}>
      <MessageText message={message} />
    </Notice>
  );
}

function ProblemSkeleton() {
  return (
    <div className="flex flex-col gap-6">
      <Skeleton className="h-6 w-3/4" />
      <Skeleton className="h-44" />
      <Skeleton className="h-14" />
      <Skeleton className="h-20" />
      <Skeleton className="h-28" />
    </div>
  );
}
