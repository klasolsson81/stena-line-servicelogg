import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { errorPageTexts as texts } from './texts';

// Shown instead of React Router's default error page, which prints the error and its stack trace.
export function ErrorPage() {
  return (
    <main className="px-4 py-6 lg:px-8">
      <Page title={texts.title}>
        <p>{texts.detail}</p>
        <button
          type="button"
          className={`${buttonClassName('primary')} self-start`}
          onClick={() => window.location.reload()}
        >
          {texts.reload}
        </button>
      </Page>
    </main>
  );
}
