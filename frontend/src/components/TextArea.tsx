import type { ComponentProps } from 'react';
import { controlClassName } from './control';
import { Field } from './Field';

interface TextAreaProps extends Omit<ComponentProps<'textarea'>, 'id' | 'className'> {
  label: string;
  hint?: string;
  error?: string;
}

export function TextArea({ label, hint, error, required, ...textareaProps }: TextAreaProps) {
  return (
    <Field label={label} required={required} hint={hint} error={error}>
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
