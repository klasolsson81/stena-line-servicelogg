import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Info } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';
import { useSignedInSession } from '../auth/session';
import { Alert } from '../components/Alert';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { ChoiceGroup, type Choice } from '../components/ChoiceGroup';
import { MessageText, type Message } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { severities, type ProblemSeverity } from '../components/severityStyles';
import { TextArea } from '../components/TextArea';
import { TextField } from '../components/TextField';
import { ApiError } from '../lib/apiClient';
import { focusInView } from '../lib/focus';
import { rejectedFields } from '../lib/rejectedFields';
import { paths } from '../paths';
import { createProblem } from '../problems/createProblem';
import { openProblemsKey } from '../problems/openProblems';
import {
  maxLengths,
  problemCategories,
  severitiesInForm,
  type NewProblem,
  problemKey,
  type ProblemCategory,
} from '../problems/problem';
import { categoryLabels, logProblemTexts as texts } from '../problems/texts';
import type { SavedProblemState } from '../problems/useSavedProblem';

type Answers = { [Field in keyof NewProblem]: NewProblem[Field] | '' };
type FieldErrors = Partial<Record<keyof NewProblem, string>>;

// The order of the form, which is also the order in which the first missing field gets the focus.
const fields = ['category', 'location', 'severity', 'description'] as const;

const categoryChoices: Choice<ProblemCategory>[] = problemCategories.map((category) => ({
  value: category,
  label: categoryLabels[category],
}));

const severityChoices: Choice<ProblemSeverity>[] = severitiesInForm.map((severity) => {
  const { label, Icon, color, selected } = severities[severity];
  return {
    value: severity,
    label,
    icon: <Icon aria-hidden="true" size={28} strokeWidth={2.5} />,
    className: color,
    selectedClassName: selected,
  };
});

// V-3. From V-2 it takes 4 taps plus text: Logga problem, a category, a severity and Spara problem.
export function LogProblemPage() {
  const { unitType } = useSignedInSession();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const create = useMutation({ mutationFn: createProblem });
  const [answers, setAnswers] = useState<Answers>({
    category: '',
    location: '',
    severity: '',
    description: '',
  });
  const [missing, setMissing] = useState<FieldErrors>({});
  const headingRef = useRef<HTMLHeadingElement>(null);
  const alertRef = useRef<HTMLDivElement>(null);
  const categoryRef = useRef<HTMLInputElement>(null);
  const locationRef = useRef<HTMLInputElement>(null);
  const severityRef = useRef<HTMLInputElement>(null);
  const descriptionRef = useRef<HTMLTextAreaElement>(null);

  // Focus moves to the heading when the view opens, so a screen reader says where the user is.
  useEffect(() => headingRef.current?.focus(), []);

  // The error box is at the top, far above the button in a phone, so an error from the API moves the
  // focus there. Otherwise the user would not see that the problem was not saved, or might have been.
  useEffect(() => {
    if (create.error) focusInView(alertRef.current);
  }, [create.error]);

  const fieldErrors: FieldErrors = { ...rejectedFields(create.error, texts.required), ...missing };
  const message =
    Object.keys(missing).length > 0 ? texts.errors.invalidFields : errorMessage(create.error);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // A second tap while the first is being sent must not create a second problem.
    if (create.isPending) return;
    create.reset();

    // A place of only spaces counts as empty, as in the API (AK-1.1.4).
    const trimmed = {
      ...answers,
      location: answers.location.trim(),
      description: answers.description.trim(),
    };
    const errors: FieldErrors = {};
    for (const field of fields) if (!trimmed[field]) errors[field] = texts.required[field];
    setMissing(errors);

    const firstMissing = fields.find((field) => errors[field]);
    if (firstMissing) {
      const refs = {
        category: categoryRef,
        location: locationRef,
        severity: severityRef,
        description: descriptionRef,
      };
      focusInView(refs[firstMissing].current);
    } else if (isComplete(trimmed)) {
      // mutate's own callbacks do not run if V-3 is gone when the answer comes, so a late answer neither
      // moves the user nor shows a receipt, also not to the next user after Logga ut.
      create.mutate(trimmed, {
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
          <ChoiceGroup
            legend={texts.labels.category}
            name="category"
            layout="grid"
            choices={categoryChoices}
            value={answers.category}
            onChange={(category) => setAnswers({ ...answers, category })}
            note={
              <Notice icon={<Info aria-hidden="true" size={24} />}>
                <MessageText message={texts.safetyNotice} />
              </Notice>
            }
            error={fieldErrors.category}
            firstRef={categoryRef}
          />
          <TextField
            ref={locationRef}
            label={texts.labels.location}
            name="location"
            required
            maxLength={maxLengths.location}
            autoComplete="off"
            hint={texts.locationHint}
            value={answers.location}
            onChange={(event) => setAnswers({ ...answers, location: event.target.value })}
            error={fieldErrors.location}
          />
          <ChoiceGroup
            legend={texts.labels.severity}
            name="severity"
            layout="stacked"
            choices={severityChoices}
            value={answers.severity}
            onChange={(severity) => setAnswers({ ...answers, severity })}
            error={fieldErrors.severity}
            firstRef={severityRef}
          />
          <TextArea
            ref={descriptionRef}
            label={texts.labels.description}
            name="description"
            required
            maxLength={maxLengths.description}
            hint={texts.descriptionHint}
            value={answers.description}
            onChange={(event) => setAnswers({ ...answers, description: event.target.value })}
            error={fieldErrors.description}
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

function isComplete(answers: Answers): answers is NewProblem {
  return fields.every((field) => answers[field] !== '');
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
