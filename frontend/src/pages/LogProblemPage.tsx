import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { useSignedInSession } from '../auth/session';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { RequiredNote } from '../components/Field';
import { MessageText } from '../components/MessageText';
import { Page } from '../components/Page';
import { apiErrorMessage } from '../lib/apiErrorMessage';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { paths } from '../paths';
import { cancelledProblemKey } from '../problems/useCancelledProblem';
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
import { logProblemTexts as texts, problemFormTexts, similarProblemTexts } from '../problems/texts';
import { SimilarProblemWarning } from '../problems/SimilarProblemWarning';
import { similarProblemsKey, useSimilarProblems } from '../problems/similarProblems';
import type { SavedProblemState } from '../problems/useSavedProblem';

// V-3. From V-2 it takes 4 taps plus text: Logga problem, a category, a severity and Spara problem. A warning
// about a similar open problem adds no tap: the save button then reads Spara ändå (UC-1.A3).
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
  const similar = useSimilarProblems(answers.category, answers.location);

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
    Object.keys(missing).length > 0
      ? texts.errors.invalidFields
      : apiErrorMessage(create.error, texts.errors, {
          400: texts.errors.invalidFields,
          403: texts.errors.forbidden,
          409: texts.errors.noOngoingDeparture,
        });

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
          // The page is still mounted until the navigation, so the answer is marked old without a new read.
          void queryClient.invalidateQueries({ queryKey: similarProblemsKey, refetchType: 'none' });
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
          {/* Always on the page, so that a screen reader reads the text when it is filled in. */}
          <p role="status" className="sr-only">
            {similar.length > 0 ? similarProblemTexts.announcement : ''}
          </p>
          {similar.length > 0 && <SimilarProblemWarning problems={similar} />}
          <RequiredNote />
          <BottomActions>
            {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
            <div className="flex gap-3">
              {similar.length > 0 && (
                <Link
                  to={paths.overview}
                  onClick={() => queryClient.setQueryData(cancelledProblemKey, true)}
                  className={`${buttonClassName()} flex-1 md:flex-none`}
                >
                  {similarProblemTexts.cancel}
                </Link>
              )}
              <button
                type="submit"
                aria-disabled={create.isPending}
                className={`${buttonClassName('primary')} flex-1 aria-disabled:cursor-wait md:flex-none`}
              >
                {create.isPending
                  ? texts.submitting
                  : similar.length > 0
                    ? similarProblemTexts.submitAnyway
                    : texts.submit}
              </button>
            </div>
          </BottomActions>
        </form>
      </Page>
    </div>
  );
}
