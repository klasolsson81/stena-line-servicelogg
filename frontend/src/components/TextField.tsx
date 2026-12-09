import { CircleAlert } from 'lucide-react';
import { useId, type ComponentProps } from 'react';

interface TextFieldProps extends Omit<ComponentProps<'input'>, 'id' | 'className'> {
  label: string;
  error?: string;
}

// A labelled input. The error is linked with aria-describedby, so a screen reader reads it with the
// field.
export function TextField({ label, error, ...inputProps }: TextFieldProps) {
  const id = useId();
  const errorId = `${id}-error`;

  return (
    <div className="flex flex-col gap-2">
      <label htmlFor={id} className="text-lg font-bold">
        {label}
      </label>
      <input
        id={id}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        className="min-h-14 w-full rounded border border-line-strong bg-surface px-4 py-3 text-text focus-visible:border-focus focus-visible:outline-offset-0 aria-invalid:border-high"
        {...inputProps}
      />
      {error && (
        <p id={errorId} className="flex items-center gap-2 text-high">
          <CircleAlert aria-hidden="true" size={20} className="shrink-0" />
          {error}
        </p>
      )}
    </div>
  );
}
