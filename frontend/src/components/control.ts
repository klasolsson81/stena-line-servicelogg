// Shared by the text fields, so an input and a textarea look the same.
export const controlClassName =
  'w-full rounded border border-line-strong bg-surface px-4 py-3 text-text focus-visible:border-focus focus-visible:outline-offset-0 aria-invalid:border-high';

// The ids of the texts that describe a control, for aria-describedby.
export function describedBy(...ids: (string | false | undefined)[]): string | undefined {
  return ids.filter(Boolean).join(' ') || undefined;
}
