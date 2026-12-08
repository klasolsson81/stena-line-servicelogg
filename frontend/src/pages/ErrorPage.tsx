import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';

// Shown instead of React Router's default error page, which prints the error and its stack trace.
export function ErrorPage() {
  return (
    <main className="px-4 py-6 lg:px-8">
      <Page title="Något gick fel">
        <p>Ladda om sidan och försök igen.</p>
        <button
          type="button"
          className={`${buttonClassName('primary')} self-start`}
          onClick={() => window.location.reload()}
        >
          Ladda om
        </button>
      </Page>
    </main>
  );
}
