import { Plus } from 'lucide-react';
import { Link } from 'react-router';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { paths } from '../paths';

export function OverviewPage() {
  return (
    <Page title="Översikt för enheten">
      <p className="text-text-muted">Vyn byggs i US-1.2 (#75).</p>
      <Link to={paths.logProblem} className={`${buttonClassName('primary')} md:self-start`}>
        <Plus aria-hidden="true" size={20} />
        Logga problem
      </Link>
    </Page>
  );
}
