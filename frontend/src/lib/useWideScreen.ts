import { useSyncExternalStore } from 'react';

const wide = '(min-width: 64rem)';

function subscribe(onChange: () => void) {
  const query = matchMedia(wide);
  query.addEventListener('change', onChange);
  return () => query.removeEventListener('change', onChange);
}

// True from 1024 px, where a table has room. Below it a view shows cards instead. Without matchMedia (tests) the
// screen is wide.
export function useWideScreen(): boolean {
  return useSyncExternalStore(
    typeof matchMedia === 'undefined' ? () => () => undefined : subscribe,
    () => typeof matchMedia === 'undefined' || matchMedia(wide).matches,
    () => true,
  );
}
