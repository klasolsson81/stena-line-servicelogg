import { CircleAlert } from 'lucide-react';
import { useId, type ReactNode } from 'react';
import { describedBy } from './control';
import { formTexts } from './texts';

export interface ControlProps {
  id: string;
  'aria-invalid'?: true;
  'aria-describedby'?: string;
}

interface FieldProps {
  label: string;
  required?: boolean;
  hint?: string;
  error?: string;
  // For an error that appears while the user types, which a screen reader then reads without a key to submit.
  liveError?: boolean;
  children: (control: ControlProps) => ReactNode;
}

// A labelled control with a hint and an error under it. Both are linked with aria-describedby, so a
// screen reader reads them with the field.
export function Field({ label, required, hint, error, liveError, children }: FieldProps) {
  const id = useId();
  const hintId = `${id}-hint`;
  const errorId = `${id}-error`;

  return (
    <div className="flex flex-col gap-2">
      <label htmlFor={id} className="text-lg font-bold">
        {label}
        {required && <RequiredMark />}
      </label>
      {children({
        id,
        'aria-invalid': error ? true : undefined,
        'aria-describedby': describedBy(hint && hintId, error && errorId),
      })}
      {hint && <FieldHint id={hintId}>{hint}</FieldHint>}
      {/* A live region is read only when its text changes, so it is there before the error is. While it is
          empty, the negative margin takes back the gap above it, so it does not move the hint. */}
      {liveError ? (
        <div aria-live="polite" className="empty:-mt-2">
          {error && <FieldError id={errorId}>{error}</FieldError>}
        </div>
      ) : (
        error && <FieldError id={errorId}>{error}</FieldError>
      )}
    </div>
  );
}

// The asterisk is only seen. The control's required attribute tells a screen reader.
export function RequiredMark() {
  return <span aria-hidden="true"> *</span>;
}

// Explains the asterisk, once at the end of a form that has required fields.
export function RequiredNote() {
  return <p className="text-sm text-text-muted">{formTexts.requiredNote}</p>;
}

export function FieldHint({ id, children }: { id: string; children: ReactNode }) {
  return (
    <p id={id} className="text-sm text-text-muted">
      {children}
    </p>
  );
}

export function FieldError({ id, children }: { id: string; children: ReactNode }) {
  return (
    <p id={id} className="flex items-center gap-2 text-high">
      <CircleAlert aria-hidden="true" size={20} className="shrink-0" />
      {children}
    </p>
  );
}
