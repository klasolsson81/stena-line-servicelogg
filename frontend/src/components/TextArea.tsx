import type { ComponentProps } from 'react';
import { controlClassName } from './control';
import { Field } from './Field';

interface TextAreaProps extends Omit<ComponentProps<'textarea'>, 'id' | 'className'> {
  label: string;
  hint?: string;
  error?: string;
  liveError?: boolean;
}

export function TextArea({
  label,
  hint,
  error,
  liveError,
  required,
  ...textareaProps
}: TextAreaProps) {
  return (
    <Field label={label} required={required} hint={hint} error={error} liveError={liveError}>
      {(control) => (
        <textarea
          {...control}
          required={required}
          rows={4}
          className={`min-h-28 resize-y ${controlClassName}`}
          {...textareaProps}
        />
      )}
    </Field>
  );
}
