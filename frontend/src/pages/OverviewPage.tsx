import { Plus } from 'lucide-react';
import { Link, useLocation } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { HandoverCard } from '../handover/HandoverCard';
import { paths } from '../paths';
import { SavedProblemNotice } from '../problems/SavedProblemNotice';
import { useSavedProblem } from '../problems/useSavedProblem';

// Each history entry gets its own overview, so Back from the receipt shows the overview without it.
export function OverviewPage() {
  const { key } = useLocation();
  return <Overview key={key} />;
}

function Overview() {
  const { role } = useSignedInSession();
  const savedProblem = useSavedProblem();
  return (
    <Page title="Översikt för enheten">
      {savedProblem && <SavedProblemNotice problem={savedProblem} />}
      <HandoverCard />
      <p className="text-text-muted">Vyn byggs i US-1.2 (#75).</p>
      {can(role, 'logProblem') && (
        <BottomActions>
          <Link to={paths.logProblem} className={`${buttonClassName('primary')} w-full md:w-auto`}>
            <Plus aria-hidden="true" size={24} />
            Logga problem
          </Link>
        </BottomActions>
      )}
    </Page>
  );
}
