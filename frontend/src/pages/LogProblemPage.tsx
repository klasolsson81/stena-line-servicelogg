import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';
import { useSignedInSession } from '../auth/session';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { MessageText, type Message } from '../components/MessageText';
import { Page } from '../components/Page';
import { ApiError } from '../lib/apiClient';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { paths } from '../paths';
import { createProblem } from '../problems/createProblem';
import { openProblemsKey } from '../problems/openProblems';
import { problemKey } from '../problems/problem';
import { ProblemFieldset } from '../problems/ProblemFieldset';
import {
  checkAnswers,
  emptyAnswers,
  focusFirstMissing,
  useProblemFieldRefs,
  type ProblemAnswers,
  type ProblemFieldErrors,
} from '../problems/problemForm';
import { logProblemTexts as texts, problemFormTexts } from '../problems/texts';
import type { SavedProblemState } from '../problems/useSavedProblem';

// V-3. From V-2 it takes 4 taps plus text: Logga problem, a category, a severity and Spara problem.
export function LogProblemPage() {
  const { unitType } = useSignedInSession();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const create = useMutation({ mutationFn: createProblem });
  const [answers, setAnswers] = useState<ProblemAnswers>(emptyAnswers);
  const [missing, setMissing] = useState<ProblemFieldErrors>({});
  const headingRef = useRef<HTMLHeadingElement>(null);
  const alertRef = useRef<HTMLDivElement>(null);
  const fieldRefs = useProblemFieldRefs();

  // Focus moves to the heading when the view opens, so a screen reader says where the user is.
  useEffect(() => headingRef.current?.focus(), []);

  // The error box is at the top, far above the button in a phone, so an error from the API moves the
  // focus there. Otherwise the user would not see that the problem was not saved, or might have been.
  useEffect(() => {
    if (create.error) focusInView(alertRef.current);
  }, [create.error]);

  const fieldErrors: ProblemFieldErrors = {
    ...rejectedFields(create.error, problemFormTexts.required),
    ...missing,
  };
  const message =
    Object.keys(missing).length > 0 ? texts.errors.invalidFields : errorMessage(create.error);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // A second tap while the first is being sent must not create a second problem.
    if (create.isPending) return;
    create.reset();

    const { fields, missing: nowMissing } = checkAnswers(answers);
    setMissing(nowMissing);
    focusFirstMissing(fieldRefs, nowMissing);
    if (fields) {
      // mutate's own callbacks do not run if V-3 is gone when the answer comes, so a late answer neither
      // moves the user nor shows a receipt, also not to the next user after Logga ut.
      create.mutate(fields, {
        onSuccess: (saved) => {
          queryClient.setQueryData(problemKey(saved.id), saved);
          // The overview fetches the list again instead of showing it without the new problem.
          void queryClient.resetQueries({ queryKey: openProblemsKey });
          void navigate(paths.overview, {
            replace: true,
            state: { savedProblemId: saved.id } satisfies SavedProblemState,
          });
        },
      });
    }
  }

  // A form across a whole computer screen is hard to read, so V-3 keeps the width of a column.
  return (
    <div className="max-w-2xl">
      <Page title={texts.title} headingRef={headingRef}>
        {unitType && <p className="text-text-muted">{texts.loggedOn[unitType]}</p>}
        {message && (
          <Alert ref={alertRef}>
            <MessageText message={message} />
          </Alert>
        )}
        <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
          <ProblemFieldset
            answers={answers}
            onChange={setAnswers}
            errors={fieldErrors}
            {...fieldRefs}
          />
          <p className="text-sm text-text-muted">{texts.requiredNote}</p>
          <BottomActions>
            {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
            <button
              type="submit"
              aria-disabled={create.isPending}
              className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait md:w-auto`}
            >
              {create.isPending ? texts.submitting : texts.submit}
            </button>
          </BottomActions>
        </form>
      </Page>
    </div>
  );
}

function errorMessage(error: Error | null): Message | null {
  if (!error) return null;
  if (!(error instanceof ApiError)) return texts.errors.other;
  if (error.kind === 'timeout') return texts.errors.timeout;
  if (error.kind === 'network') return texts.errors.network;
  switch (error.status) {
    case 400:
      return texts.errors.invalidFields;
    case 403:
      return texts.errors.forbidden;
    case 409:
      return texts.errors.noOngoingDeparture;
    default:
      return texts.errors.other;
  }
}
