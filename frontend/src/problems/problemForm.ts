import { useRef } from 'react';
import { focusInView } from '../lib/focus';
import type { ProblemFields } from './problem';
import { problemFormTexts } from './texts';

// The form's answers: '' until a choice is made or text is written.
export type ProblemAnswers = { [Field in keyof ProblemFields]: ProblemFields[Field] | '' };

export type ProblemFieldErrors = Partial<Record<keyof ProblemFields, string>>;

// The order of the form, which is also the order in which the first missing field gets the focus.
const fieldOrder = ['category', 'location', 'severity', 'description'] as const;

export const emptyAnswers: ProblemAnswers = {
  category: '',
  location: '',
  severity: '',
  description: '',
};

export function answersOf({ category, location, severity, description }: ProblemFields) {
  return { category, location, severity, description } satisfies ProblemAnswers;
}

// The texts are trimmed, as the API trims them, so a place of only spaces counts as empty
// (AK-1.1.4). The fields are returned only when nothing is missing.
export function checkAnswers(answers: ProblemAnswers): {
  fields?: ProblemFields;
  missing: ProblemFieldErrors;
} {
  const trimmed = {
    ...answers,
    location: answers.location.trim(),
    description: answers.description.trim(),
  };
  const missing: ProblemFieldErrors = {};
  for (const field of fieldOrder) {
    if (!trimmed[field]) missing[field] = problemFormTexts.required[field];
  }
  return isComplete(trimmed) ? { fields: trimmed, missing } : { missing };
}

function isComplete(answers: ProblemAnswers): answers is ProblemFields {
  return fieldOrder.every((field) => answers[field] !== '');
}

export type ProblemFieldRefs = ReturnType<typeof useProblemFieldRefs>;

// The first control of each field, so that the first missing field can get the focus.
export function useProblemFieldRefs() {
  return {
    categoryRef: useRef<HTMLInputElement>(null),
    locationRef: useRef<HTMLInputElement>(null),
    severityRef: useRef<HTMLInputElement>(null),
    descriptionRef: useRef<HTMLTextAreaElement>(null),
  };
}

export function focusFirstMissing(refs: ProblemFieldRefs, missing: ProblemFieldErrors) {
  const first = fieldOrder.find((field) => missing[field]);
  if (first) focusInView(refs[`${first}Ref`].current);
}
