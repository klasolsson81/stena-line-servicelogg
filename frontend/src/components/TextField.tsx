import type { ComponentProps } from 'react';
import { controlClassName } from './control';
import { Field } from './Field';

interface TextFieldProps extends Omit<ComponentProps<'input'>, 'id' | 'className'> {
  label: string;
  hint?: string;
  error?: string;
}

export function TextField({ label, hint, error, required, ...inputProps }: TextFieldProps) {
  return (
    <Field label={label} required={required} hint={hint} error={error}>
      {(control) => (
        <input
          {...control}
          required={required}
          className={`min-h-14 ${controlClassName}`}
          {...inputProps}
        />
      )}
    </Field>
  );
}
