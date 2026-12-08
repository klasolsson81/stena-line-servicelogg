import { Link } from 'react-router';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { paths } from '../paths';

export function NotFoundPage() {
  return (
    <Page title="Sidan finns inte">
      <p>Adressen pekar inte på någon sida i appen.</p>
      <Link to={paths.overview} className={`${buttonClassName('primary')} self-start`}>
        Till översikten
      </Link>
    </Page>
  );
}
