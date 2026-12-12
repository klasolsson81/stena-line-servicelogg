import type { ReactNode } from 'react';
import { ForbiddenPage } from '../pages/ForbiddenPage';
import { can, type Ability } from './access';
import { useSignedInSession } from './session';

// Shows Ingen behörighet instead of a view that the API would deny the role, for example a form that
// could never be saved.
export function RequireRole({ ability, children }: { ability: Ability; children: ReactNode }) {
  const { role, unitType } = useSignedInSession();
  return can(role, ability, unitType) ? children : <ForbiddenPage />;
}
