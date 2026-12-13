import { Link } from 'react-router';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { paths } from '../paths';
import { notFoundTexts as texts } from './texts';

export function NotFoundPage() {
  return (
    <Page title={texts.title}>
      <p>{texts.detail}</p>
      <Link to={paths.overview} className={`${buttonClassName('primary')} self-start`}>
        {texts.toOverview}
      </Link>
    </Page>
  );
}
