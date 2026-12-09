import { Plus } from 'lucide-react';
import { Link, useLocation } from 'react-router';
import { can } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { paths } from '../paths';
import { SavedProblemNotice, type SavedProblemState } from '../problems/SavedProblemNotice';

export function OverviewPage() {
  const { role } = useSignedInSession();
  const { savedProblem } = (useLocation().state ?? {}) as Partial<SavedProblemState>;
  return (
    <Page title="Översikt för enheten">
      {savedProblem && <SavedProblemNotice problem={savedProblem} />}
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
