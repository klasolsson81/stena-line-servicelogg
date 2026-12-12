import { Link } from 'react-router';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { MessageText } from '../components/MessageText';
import { paths } from '../paths';
import { problemPageTexts as texts } from './texts';

// Another unit's problem, a closed one and one that does not exist all give 404 (MB-1.1). Trying again
// does not change that, so the view says so and leads back instead.
export function ProblemNotFound() {
  return (
    <Alert>
      <MessageText message={texts.notFound} />
      <Link to={paths.overview} className={buttonClassName('secondary')}>
        {texts.toOverview}
      </Link>
    </Alert>
  );
}
