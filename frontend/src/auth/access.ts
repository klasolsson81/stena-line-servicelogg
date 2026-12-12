import { paths } from '../paths';
import type { Role } from './session';

export type Ability =
  | 'logProblem'
  | 'closeProblem'
  | 'assignProblem'
  | 'writeHandoverNote'
  | 'viewRecurringProblems'
  | 'searchArchive';

// From the permission matrix in docs/06-teknisk-plan.md (#33). The interface only hides what the API
// would deny. The API decides.
const rolesThatCan: Record<Ability, readonly Role[]> = {
  logProblem: ['Personal', 'Skiftledare'],
  closeProblem: ['Skiftledare'],
  assignProblem: ['Skiftledare'],
  writeHandoverNote: ['Skiftledare'],
  viewRecurringProblems: ['Ruttansvarig'],
  searchArchive: ['Ruttansvarig'],
};

export function can(role: Role, ability: Ability): boolean {
  return rolesThatCan[ability].includes(role);
}

// The view each role comes to after logging in (docs/05-design/README.md, Startvy per roll).
export function startPath(role: Role): string {
  return role === 'Ruttansvarig' ? paths.recurringProblems : paths.overview;
}
