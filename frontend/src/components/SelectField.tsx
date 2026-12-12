import type { ComponentProps } from 'react';
import { controlClassName } from './control';
import { Field } from './Field';

interface SelectFieldProps extends Omit<ComponentProps<'select'>, 'id' | 'className'> {
  label: string;
  hint?: string;
}

export function SelectField({ label, hint, children, ...selectProps }: SelectFieldProps) {
  return (
    <Field label={label} hint={hint}>
      {(control) => (
        <select {...control} className={`min-h-14 ${controlClassName}`} {...selectProps}>
          {children}
        </select>
      )}
    </Field>
  );
}
