import { useInfiniteQuery } from '@tanstack/react-query';
import { apiFetch } from '../lib/apiClient';
import { problemCategories, type Problem, type ProblemCategory } from '../problems/problem';

// PagedResult<ProblemDto> in the API.
interface ArchivePage {
  items: Problem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type ArchivePeriod = '30' | '365' | 'all';

// What the form says. A unit is "ship:1" or "terminal:2", since a ship and a terminal can have the same id.
export interface ArchiveFilters {
  q: string;
  unit: string;
  category: ProblemCategory | '';
  status: 'Fixed' | 'CannotBeFixedOnboard' | '';
  period: ArchivePeriod;
}

export const defaultFilters: ArchiveFilters = {
  q: '',
  unit: '',
  category: '',
  status: '',
  period: '365',
};

const periods: ArchivePeriod[] = ['30', '365', 'all'];
const closedStatuses = ['Fixed', 'CannotBeFixedOnboard'] as const;

// The filters in the address, so that they are there when the user comes back to the archive. What is not a
// filter, or has a value that does not exist, is left out, and the filter then stands on its default.
export function filtersFromSearch(search: URLSearchParams): ArchiveFilters {
  const category = search.get('category');
  const status = search.get('status');
  const period = search.get('period');
  const unit = search.get('unit');
  return {
    q: search.get('q') ?? defaultFilters.q,
    unit: unit !== null && /^(ship|terminal):[1-9]\d*$/.test(unit) ? unit : defaultFilters.unit,
    category: problemCategories.find((known) => known === category) ?? defaultFilters.category,
    status: closedStatuses.find((known) => known === status) ?? defaultFilters.status,
    period: periods.find((known) => known === period) ?? defaultFilters.period,
  };
}

// Only what differs from the defaults, so that the address of an untouched archive is /archive.
export function searchFromFilters(filters: ArchiveFilters): URLSearchParams {
  const params = new URLSearchParams();
  for (const key of Object.keys(defaultFilters) as (keyof ArchiveFilters)[]) {
    if (filters[key] !== defaultFilters[key]) params.set(key, filters[key]);
  }
  return params;
}

export const sameFilters = (a: ArchiveFilters, b: ArchiveFilters) =>
  searchFromFilters(a).toString() === searchFromFilters(b).toString();

const pageSize = 20;
const dayInMilliseconds = 24 * 60 * 60 * 1000;

// The query that GET /api/archive reads. Whole days in UTC, as the API counts them.
export function archiveSearch(filters: ArchiveFilters, page: number, now = new Date()): string {
  const params = new URLSearchParams();
  const q = filters.q.trim();
  if (q) params.set('q', q);
  if (filters.category) params.set('category', filters.category);
  if (filters.status) params.set('status', filters.status);
  const [unitType, unitId] = filters.unit.split(':');
  if (unitType === 'ship') params.set('shipId', unitId!);
  if (unitType === 'terminal') params.set('terminalId', unitId!);
  if (filters.period !== 'all') {
    const from = new Date(now.getTime() - Number(filters.period) * dayInMilliseconds);
    params.set('from', from.toISOString().slice(0, 10));
  }
  params.set('page', String(page));
  params.set('pageSize', String(pageSize));
  return params.toString();
}

// The pages that have been fetched, as one list. "Visa fler" fetches the next page.
export function useArchive(filters: ArchiveFilters) {
  return useInfiniteQuery({
    queryKey: ['archive', filters],
    queryFn: ({ pageParam, signal }) =>
      apiFetch<ArchivePage>(`/api/archive?${archiveSearch(filters, pageParam)}`, { signal }),
    initialPageParam: 1,
    getNextPageParam: (last, all) =>
      all.reduce((shown, page) => shown + page.items.length, 0) < last.totalCount
        ? last.page + 1
        : undefined,
    select: (data) => ({
      // A problem that was closed while the user was paging has moved, and can be on two pages.
      problems: [
        ...new Map(
          data.pages.flatMap((page) => page.items).map((item) => [item.id, item]),
        ).values(),
      ],
      totalCount: data.pages.at(-1)!.totalCount,
    }),
  });
}
