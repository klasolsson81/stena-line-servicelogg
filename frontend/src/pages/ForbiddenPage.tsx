import { Link } from 'react-router';
import { startPath } from '../auth/access';
import { useSignedInSession } from '../auth/session';
import { sessionTexts } from '../auth/texts';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';

const texts = sessionTexts.forbidden;

export function ForbiddenPage() {
  const { role } = useSignedInSession();
  return (
    <Page title={texts.title}>
      <p>{texts.detail}</p>
      <Link to={startPath(role)} className={`${buttonClassName('primary')} self-start`}>
        {texts.toStart}
      </Link>
    </Page>
  );
}
