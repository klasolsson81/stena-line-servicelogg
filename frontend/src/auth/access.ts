import { paths } from '../paths';
import type { Role, UnitType } from './session';

export type Ability =
  | 'logProblem'
  | 'closeProblem'
  | 'assignProblem'
  | 'writeHandoverNote'
  | 'viewRecurringProblems'
  | 'searchArchive'
  | 'writePassengerMessages';

// From the permission matrix in docs/06-teknisk-plan.md (#33). The interface only hides what the API
// would deny. The API decides.
const rolesThatCan: Record<Ability, readonly Role[]> = {
  logProblem: ['Personal', 'Skiftledare'],
  closeProblem: ['Skiftledare'],
  assignProblem: ['Skiftledare'],
  writeHandoverNote: ['Skiftledare'],
  viewRecurringProblems: ['Ruttansvarig'],
  searchArchive: ['Ruttansvarig'],
  writePassengerMessages: ['Skiftledare'],
};

// Passenger messages belong to a departure, so only a shift leader on a ship writes them (KF-7, KF-13).
const unitTypeFor: Partial<Record<Ability, UnitType>> = { writePassengerMessages: 'Ship' };

export function can(role: Role, ability: Ability, unitType: UnitType | null = null): boolean {
  const requiredUnit = unitTypeFor[ability];
  return rolesThatCan[ability].includes(role) && (!requiredUnit || requiredUnit === unitType);
}

// The view each role comes to after logging in (docs/05-design/README.md, Startvy per roll).
export function startPath(role: Role): string {
  return role === 'Ruttansvarig' ? paths.recurringProblems : paths.overview;
}
