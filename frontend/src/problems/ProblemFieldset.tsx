import { Info } from 'lucide-react';
import { ChoiceGroup, type Choice } from '../components/ChoiceGroup';
import { MessageText } from '../components/MessageText';
import { Notice } from '../components/Notice';
import { severities, type ProblemSeverity } from '../components/severityStyles';
import { TextArea } from '../components/TextArea';
import { TextField } from '../components/TextField';
import { maxLengths, problemCategories, severitiesInForm, type ProblemCategory } from './problem';
import type { ProblemAnswers, ProblemFieldErrors, ProblemFieldRefs } from './problemForm';
import { categoryLabels, problemFormTexts as texts } from './texts';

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

interface ProblemFieldsetProps extends ProblemFieldRefs {
  answers: ProblemAnswers;
  onChange: (answers: ProblemAnswers) => void;
  errors: ProblemFieldErrors;
  // A disabled fieldset disables every control in it, so the form is read-only (AK-1.3.4).
  readOnly?: boolean;
}

// The four fields of a problem, the same in V-3 Logga problem and V-4 Problem. Read-only, it shows the
// problem without what only filling in needs: the required marks, the hints and the safety notice.
export function ProblemFieldset({
  answers,
  onChange,
  errors,
  categoryRef,
  locationRef,
  severityRef,
  descriptionRef,
  readOnly = false,
}: ProblemFieldsetProps) {
  return (
    <fieldset disabled={readOnly} className="flex min-w-0 flex-col gap-6">
      <ChoiceGroup
        legend={texts.labels.category}
        name="category"
        layout="grid"
        choices={categoryChoices}
        value={answers.category}
        onChange={(category) => onChange({ ...answers, category })}
        required={!readOnly}
        note={
          readOnly ? undefined : (
            <Notice icon={<Info aria-hidden="true" size={24} />}>
              <MessageText message={texts.safetyNotice} />
            </Notice>
          )
        }
        error={errors.category}
        firstRef={categoryRef}
      />
      <TextField
        ref={locationRef}
        label={texts.labels.location}
        name="location"
        required={!readOnly}
        maxLength={maxLengths.location}
        autoComplete="off"
        hint={readOnly ? undefined : texts.locationHint}
        value={answers.location}
        onChange={(event) => onChange({ ...answers, location: event.target.value })}
        error={errors.location}
      />
      <ChoiceGroup
        legend={texts.labels.severity}
        name="severity"
        layout="stacked"
        choices={severityChoices}
        value={answers.severity}
        onChange={(severity) => onChange({ ...answers, severity })}
        required={!readOnly}
        error={errors.severity}
        firstRef={severityRef}
      />
      <TextArea
        ref={descriptionRef}
        label={texts.labels.description}
        name="description"
        required={!readOnly}
        maxLength={maxLengths.description}
        hint={readOnly ? undefined : texts.descriptionHint}
        value={answers.description}
        onChange={(event) => onChange({ ...answers, description: event.target.value })}
        error={errors.description}
      />
    </fieldset>
  );
}
