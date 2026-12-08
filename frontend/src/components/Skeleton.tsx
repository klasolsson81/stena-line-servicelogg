export function Skeleton({ className = '' }: { className?: string }) {
  return (
    <div
      aria-hidden="true"
      className={`rounded bg-line/60 motion-safe:animate-pulse ${className}`}
    />
  );
}
