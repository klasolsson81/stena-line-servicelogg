// Shared by the text fields, so an input and a textarea look the same. A disabled field, in a read-only
// form, gets the page's background, so it does not look like a field to write in.
export const controlClassName =
  'w-full rounded border border-line-strong bg-surface px-4 py-3 text-text focus-visible:border-focus focus-visible:outline-offset-0 disabled:cursor-not-allowed disabled:bg-bg aria-invalid:border-high';

// The ids of the texts that describe a control, for aria-describedby.
export function describedBy(...ids: (string | false | undefined)[]): string | undefined {
  return ids.filter(Boolean).join(' ') || undefined;
}
