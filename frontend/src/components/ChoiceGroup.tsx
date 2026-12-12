import { Check } from 'lucide-react';
import { useId, type ReactNode, type Ref } from 'react';
import { describedBy } from './control';
import { FieldError, RequiredMark } from './Field';

export interface Choice<T extends string> {
  value: T;
  label: string;
  // A line under the label that says what the choice means. It describes the choice to a screen reader
  // without being part of its name.
  hint?: string;
  icon?: ReactNode;
  // Replaces the accent colours of the selected option, for example with the severity's colour.
  selectedClassName?: string;
  className?: string;
}

interface ChoiceGroupProps<T extends string> {
  legend: string;
  name: string;
  choices: readonly Choice<T>[];
  value: T | '';
  onChange: (value: T) => void;
  // stacked puts the icon above the text, as for the severities, and list puts each choice on a row
  // of its own, for choices with a hint.
  layout: 'grid' | 'stacked' | 'list';
  note?: ReactNode;
  required?: boolean;
  error?: string;
  firstRef?: Ref<HTMLInputElement>;
}

// Restaurang/butik breaks after the slash rather than inside a word.
const breakAfterSlash = (label: string) =>
  label
    .split('/')
    .flatMap((part, index) => (index === 0 ? [part] : ['/', <wbr key={index} />, part]));

const columns = { grid: 'grid-cols-2', stacked: 'grid-cols-3', list: 'grid-cols-1' };

// A choice that cannot be made has the background of a locked text field. The chosen one keeps its
// colours, so it still shows what is chosen.
const lockedWhenDisabled = 'peer-[:disabled:not(:checked)]:bg-bg';

const accentWhenSelected =
  'peer-checked:border-accent peer-checked:bg-accent-subtle peer-checked:text-accent-strong';

// Radio buttons that look like buttons: one tap selects, and nothing is selected from the start. The
// input covers its button, so the whole button is the target also for a screen reader on a phone.
export function ChoiceGroup<T extends string>({
  legend,
  name,
  choices,
  value,
  onChange,
  layout,
  note,
  required = true,
  error,
  firstRef,
}: ChoiceGroupProps<T>) {
  const id = useId();
  const noteId = `${id}-note`;
  const errorId = `${id}-error`;
  const stacked = layout === 'stacked';

  return (
    <fieldset
      role="radiogroup"
      aria-required={required}
      aria-invalid={error ? true : undefined}
      aria-describedby={describedBy(note !== undefined && noteId, error && errorId)}
      className="flex flex-col gap-2"
    >
      <legend className="mb-2 text-lg font-bold">
        {legend}
        {required && <RequiredMark />}
      </legend>
      <div className={`grid gap-2 ${columns[layout]}`}>
        {choices.map((choice, index) => (
          <label key={choice.value} className="group relative flex">
            <input
              ref={index === 0 ? firstRef : undefined}
              type="radio"
              name={name}
              value={choice.value}
              checked={value === choice.value}
              onChange={() => onChange(choice.value)}
              aria-labelledby={choice.hint && `${id}-${choice.value}`}
              aria-describedby={choice.hint && `${id}-${choice.value}-hint`}
              className="peer absolute inset-0 m-0 size-full cursor-pointer opacity-0 disabled:cursor-not-allowed"
            />
            <span
              className={`flex w-full min-w-0 items-center gap-2 rounded border bg-surface px-3 py-2 font-bold peer-checked:border-3 peer-checked:px-[calc(--spacing(3)-2px)] peer-checked:py-[calc(--spacing(2)-2px)] peer-focus-visible:outline-3 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-focus ${
                stacked ? 'min-h-20 flex-col justify-center gap-1' : 'min-h-14'
              } ${error ? 'border-high' : 'border-line-strong'} ${lockedWhenDisabled} ${choice.className ?? ''} ${
                choice.selectedClassName ?? accentWhenSelected
              }`}
            >
              {choice.icon}
              {/* At 320 px even Restaurang/ is wider than its button, so it may break anywhere. */}
              {choice.hint ? (
                <span className="flex min-w-0 flex-col gap-1 py-1">
                  <span id={`${id}-${choice.value}`}>{choice.label}</span>
                  <span id={`${id}-${choice.value}-hint`} className="font-regular">
                    {choice.hint}
                  </span>
                </span>
              ) : (
                <span className="min-w-0 wrap-anywhere">{breakAfterSlash(choice.label)}</span>
              )}
              {/* Its space is kept when it is hidden, so selecting never moves the buttons. */}
              {!stacked && (
                <Check
                  aria-hidden="true"
                  size={24}
                  className="invisible ml-auto shrink-0 group-has-checked:visible"
                />
              )}
            </span>
          </label>
        ))}
      </div>
      {error && <FieldError id={errorId}>{error}</FieldError>}
      {note !== undefined && <div id={noteId}>{note}</div>}
    </fieldset>
  );
}
