type ButtonVariant = 'primary' | 'secondary';
type ButtonSize = 'large' | 'small';

const base =
  'inline-flex items-center justify-center gap-2 rounded border font-bold no-underline transition-colors duration-150 disabled:cursor-not-allowed disabled:opacity-50';

// Small is for a button on each row of a list. It keeps a tap target of at least 44 px.
const sizes: Record<ButtonSize, string> = {
  large: 'min-h-14 px-6 py-2 text-lg',
  small: 'min-h-tap px-4 py-1',
};

const variants: Record<ButtonVariant, string> = {
  primary: 'border-accent bg-accent text-on-accent hover:bg-accent-strong',
  secondary: 'border-line-strong bg-surface text-text hover:bg-bg',
};

// Shared by <button> and <Link>, so a link that looks like a button gets the same style.
export function buttonClassName(
  variant: ButtonVariant = 'secondary',
  size: ButtonSize = 'large',
): string {
  return `${base} ${sizes[size]} ${variants[variant]}`;
}
