import { Hourglass, Info } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent, type ReactNode, type Ref } from 'react';
import { Navigate } from 'react-router';
import { startPath } from '../auth/access';
import { logIn, type Credentials } from '../auth/login';
import { useSession, useSessionExpired } from '../auth/session';
import { loginTexts as texts, type Message } from '../auth/texts';
import { Alert } from '../components/Alert';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';
import { TextField } from '../components/TextField';
import { ApiError } from '../lib/apiClient';

// How long the login may take before the page says that the server is starting.
const SLOW_RESPONSE_MS = 3_000;

type FieldErrors = Partial<Record<keyof Credentials, string>>;

export function LoginPage() {
  const session = useSession();
  const expired = useSessionExpired();
  const login = useLogin();
  const slow = useIsSlow(login.pending, SLOW_RESPONSE_MS);
  const [credentials, setCredentials] = useState<Credentials>({ email: '', password: '' });
  const [missing, setMissing] = useState<FieldErrors>({});
  const headingRef = useRef<HTMLHeadingElement>(null);
  const expiredRef = useRef<HTMLDivElement>(null);
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);

  // Focus moves to the heading when the page opens, or to the message after a 401, so a screen reader
  // says what happened, also after Logga ut.
  useEffect(() => {
    (expired ? expiredRef : headingRef).current?.focus();
  }, [expired]);

  if (session) return <Navigate to={startPath(session.role)} replace />;

  const fieldErrors: FieldErrors = { ...serverFieldErrors(login.error), ...missing };

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (login.pending) return;

    // A phone keyboard often adds a space after a suggested address. The password is sent as typed,
    // but only spaces count as missing.
    const email = credentials.email.trim();
    const errors: FieldErrors = {};
    if (!email) errors.email = texts.required.email;
    if (!credentials.password.trim()) errors.password = texts.required.password;
    setMissing(errors);

    if (!errors.email && !errors.password) {
      void login.submit({ email, password: credentials.password });
      return;
    }
    // The server's error from the last attempt no longer applies.
    login.clearError();
    (errors.email ? emailRef : passwordRef).current?.focus();
  }

  return (
    <main className="mx-auto flex w-full max-w-md flex-col gap-8 px-4 py-8 md:py-16">
      <div>
        <p className="text-lg font-bold">{texts.appName}</p>
        <p className="text-text-muted">{texts.tagline}</p>
      </div>
      <Page title={texts.title} headingRef={headingRef}>
        {expired && (
          <Notice ref={expiredRef} icon={<Info aria-hidden="true" size={24} />} role="status">
            <p>{texts.signedOutAfter401}</p>
          </Notice>
        )}
        {login.error && (
          <Alert>
            <MessageText message={errorMessage(login.error)} />
          </Alert>
        )}
        <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
          <TextField
            ref={emailRef}
            label={texts.email}
            name="email"
            type="email"
            autoComplete="username"
            autoCapitalize="none"
            spellCheck={false}
            value={credentials.email}
            onChange={(event) => setCredentials({ ...credentials, email: event.target.value })}
            error={fieldErrors.email}
          />
          <TextField
            ref={passwordRef}
            label={texts.password}
            name="password"
            type="password"
            autoComplete="current-password"
            value={credentials.password}
            onChange={(event) => setCredentials({ ...credentials, password: event.target.value })}
            error={fieldErrors.password}
          />
          <div className="flex flex-col">
            {/* aria-disabled instead of disabled, since a disabled button loses focus. */}
            <button
              type="submit"
              aria-disabled={login.pending}
              className={`${buttonClassName('primary')} w-full aria-disabled:cursor-wait`}
            >
              {login.pending ? texts.submitting : texts.submit}
            </button>
            <div aria-live="polite">
              {slow && (
                <div className="mt-3">
                  <Notice icon={<Hourglass aria-hidden="true" size={24} />}>
                    <MessageText message={texts.serverStarting} />
                  </Notice>
                </div>
              )}
            </div>
          </div>
        </form>
        <p className="text-sm text-text-muted">{texts.noAccount}</p>
      </Page>
    </main>
  );
}

// Own state instead of TanStack Query's useMutation, which keeps each attempt's variables, here the
// password, in its cache.
function useLogin() {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<Error | null>(null);

  async function submit(credentials: Credentials) {
    setPending(true);
    setError(null);
    try {
      await logIn(credentials);
    } catch (caught) {
      setError(caught instanceof Error ? caught : new Error(String(caught)));
    } finally {
      setPending(false);
    }
  }

  return { pending, error, submit, clearError: () => setError(null) };
}

function useIsSlow(pending: boolean, delayMs: number): boolean {
  const [slow, setSlow] = useState(false);
  useEffect(() => {
    if (!pending) return;
    const timer = setTimeout(() => setSlow(true), delayMs);
    return () => {
      clearTimeout(timer);
      setSlow(false);
    };
  }, [pending, delayMs]);
  return pending && slow;
}

function errorMessage(error: Error): Message {
  if (!(error instanceof ApiError)) return texts.errors.other;
  if (error.kind === 'timeout') return texts.errors.timeout;
  if (error.kind === 'network') return texts.errors.network;
  switch (error.status) {
    case 400:
      return texts.errors.invalidFields;
    // The same answer for a wrong e-mail and a wrong password, so the page never says which.
    case 401:
      return texts.errors.invalidCredentials;
    case 429:
      return texts.errors.tooManyAttempts;
    default:
      return texts.errors.other;
  }
}

// The API only requires both fields, and its messages are in English, so the page shows its own.
function serverFieldErrors(error: Error | null): FieldErrors {
  if (!(error instanceof ApiError)) return {};
  return {
    email: error.fieldErrors.email && texts.required.email,
    password: error.fieldErrors.password && texts.required.password,
  };
}

function MessageText({ message }: { message: Message }) {
  return (
    <p>
      <strong className="block">{message.title}</strong> {message.detail}
    </p>
  );
}

function Notice({
  icon,
  role,
  ref,
  children,
}: {
  icon: ReactNode;
  role?: 'status';
  ref?: Ref<HTMLDivElement>;
  children: ReactNode;
}) {
  return (
    <div
      ref={ref}
      role={role}
      tabIndex={ref ? -1 : undefined}
      className="flex items-start gap-3 rounded border border-line bg-surface p-4 outline-none"
    >
      <span className="shrink-0 text-text-muted">{icon}</span>
      <div>{children}</div>
    </div>
  );
}
