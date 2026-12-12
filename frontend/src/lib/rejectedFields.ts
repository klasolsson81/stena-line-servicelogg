import { ApiError } from './apiClient';

// The API's validation messages are ASP.NET Core's, in English, so each field the API rejects gets the
// view's own text for it. The views stop at the API's rules, so a rejected field is in practice a
// missing one, and the text says what to fill in.
export function rejectedFields<Field extends string>(
  error: Error | null,
  texts: Record<Field, string>,
): Partial<Record<Field, string>> {
  if (!(error instanceof ApiError)) return {};
  const fields = Object.keys(texts) as Field[];
  return Object.fromEntries(
    fields.filter((field) => error.fieldErrors[field]).map((field) => [field, texts[field]]),
  ) as Partial<Record<Field, string>>;
}
