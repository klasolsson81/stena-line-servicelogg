import type { UnitType } from '../auth/session';
import type { ProblemSeverity } from '../components/severityStyles';

// The customer's six categories (KF-14), in the order of the form. None is for safety matters, which
// are reported in the ordinary safety reporting (AK-1.1.5).
export const problemCategories = [
  'Cabin',
  'RestaurantAndShop',
  'Cleaning',
  'SignageAndWayfinding',
  'TechnologyAndWifi',
  'Other',
] as const;

export type ProblemCategory = (typeof problemCategories)[number];

export const severitiesInForm: readonly ProblemSeverity[] = ['Low', 'Medium', 'High'];

export type ProblemStatus = 'Open' | 'Fixed' | 'CannotBeFixedOnboard';

export interface DepartureRef {
  id: number;
  code: string;
  from: string;
  to: string;
  departsAt: string;
}

// ProblemDto in the API. The times are UTC and are shown in Europe/Stockholm.
export interface Problem {
  id: string;
  unitType: UnitType;
  unitId: number;
  unitName: string;
  reportedDeparture: DepartureRef | null;
  resolvedDeparture: DepartureRef | null;
  category: ProblemCategory;
  location: string;
  severity: ProblemSeverity;
  description: string;
  status: ProblemStatus;
  closingNote: string | null;
  assigneeName: string | null;
  createdByName: string;
  createdAt: string;
  closedByName: string | null;
  closedAt: string | null;
  // An open problem with High that has been open for more than one shift (US-2.3, KF-11).
  isFlagged: boolean;
  // Whether the signed-in user may change the problem, as the API decides it (US-1.3).
  canEdit: boolean;
}

// CreateProblemRequest and UpdateProblemRequest in the API: only the four fields of the form. The
// server takes the unit, the departure and the creator from the token.
export interface ProblemFields {
  category: ProblemCategory;
  location: string;
  severity: ProblemSeverity;
  description: string;
}

// The longest texts that the API accepts. The fields stop there, so the text is never too
// long, also without the spaces around it.
export const maxLengths = { location: 100, description: 500, closingNote: 500, assignee: 100 };

// The query cache's key for one problem. The cache is emptied when the session ends (lib/queryClient.ts).
export const problemKey = (id: string) => ['problems', id] as const;
