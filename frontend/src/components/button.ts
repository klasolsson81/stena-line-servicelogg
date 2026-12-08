type ButtonVariant = 'primary' | 'secondary';

const base =
  'inline-flex min-h-12 items-center justify-center gap-2 rounded border px-4 py-2 font-bold no-underline transition-colors duration-150 disabled:cursor-not-allowed disabled:opacity-50';

const variants: Record<ButtonVariant, string> = {
  primary: 'border-accent bg-accent text-on-accent hover:bg-accent-strong',
  secondary: 'border-line-strong bg-bg text-text hover:bg-surface',
};

// Shared by <button> and <Link>, so a link that looks like a button gets the same style.
export function buttonClassName(variant: ButtonVariant = 'secondary'): string {
  return `${base} ${variants[variant]}`;
}
