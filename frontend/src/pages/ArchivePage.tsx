import { Info } from 'lucide-react';
import { useSearchParams } from 'react-router';
import {
  filtersFromSearch,
  sameFilters,
  searchFromFilters,
  useArchive,
  type ArchiveFilters,
} from '../archive/archive';
import { ArchiveFilterForm } from '../archive/ArchiveFilterForm';
import { ArchiveTable } from '../archive/ArchiveTable';
import { archiveTexts } from '../archive/texts';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { Notice } from '../components/Notice';
import { Page } from '../components/Page';
import { QueryState } from '../components/QueryState';
import { ReadOnlyNotice } from '../components/ReadOnlyNotice';
import { Skeleton } from '../components/Skeleton';

export function ArchivePage() {
  const [search, setSearch] = useSearchParams();
  const filters = filtersFromSearch(search);
  const archive = useArchive(filters);

  // The filters are in the address, so that they are there when the user comes back. Searching for the same thing
  // again fetches it again, since the address does not change and nothing else would.
  const searchFor = (next: ArchiveFilters) => {
    if (sameFilters(next, filters)) void archive.refetch();
    else setSearch(searchFromFilters(next));
  };

  return (
    <Page title={archiveTexts.title}>
      <ReadOnlyNotice>{archiveTexts.readOnly}</ReadOnlyNotice>
      <p className="text-text-muted">{archiveTexts.intro}</p>
      {/* A new key shows the filters of the address when the user goes back or forward. */}
      <ArchiveFilterForm key={search.toString()} filters={filters} onSearch={searchFor} />
      {/* The heading below is made new at every search, which a screen reader does not announce. This stays. */}
      <p role="status" className="sr-only">
        {archive.data ? archiveTexts.hits(archive.data.totalCount) : ''}
      </p>
      <QueryState
        query={archive}
        skeleton={<Skeleton className="h-64 w-full" />}
        errorTexts={{ 400: archiveTexts.invalidSearch }}
      >
        {({ problems, totalCount }) => (
          <section aria-labelledby="archive-hits" className="flex flex-col gap-4">
            <h2 id="archive-hits" className="text-lg font-bold">
              {archiveTexts.hits(totalCount)}
            </h2>
            {problems.length === 0 ? (
              <Notice icon={<Info aria-hidden="true" size={24} />}>
                <p>{archiveTexts.empty}</p>
              </Notice>
            ) : (
              <>
                <ArchiveTable problems={problems} />
                <div className="flex flex-wrap items-center justify-between gap-4">
                  <p className="text-text-muted">
                    {archiveTexts.showing(problems.length, totalCount)}
                  </p>
                  {archive.hasNextPage && (
                    <button
                      type="button"
                      aria-disabled={archive.isFetchingNextPage}
                      className={`${buttonClassName('secondary')} aria-disabled:cursor-wait aria-disabled:opacity-50`}
                      onClick={
                        archive.isFetchingNextPage ? undefined : () => void archive.fetchNextPage()
                      }
                    >
                      {archive.isFetchingNextPage
                        ? archiveTexts.showingMore
                        : archiveTexts.showMore}
                    </button>
                  )}
                </div>
                {archive.isFetchNextPageError && (
                  <Alert>
                    <p>{archiveTexts.moreFailed}</p>
                  </Alert>
                )}
              </>
            )}
          </section>
        )}
      </QueryState>
    </Page>
  );
}
