type ButtonVariant = 'primary' | 'secondary';

const base =
  'inline-flex min-h-11 items-center justify-center gap-2 rounded-md px-4 font-medium transition-colors duration-150 disabled:opacity-50';

const variants: Record<ButtonVariant, string> = {
  primary: 'bg-accent text-on-accent hover:bg-accent/90',
  secondary: 'border border-line bg-page text-ink hover:bg-surface',
};

// Shared by <button> and <Link>, so a link that looks like a button gets the same style.
export function buttonClassName(variant: ButtonVariant = 'secondary'): string {
  return `${base} ${variants[variant]}`;
}
