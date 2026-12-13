import { Link, NavLink, Outlet } from 'react-router';
import { can, type Ability } from '../auth/access';
import { logOut } from '../auth/login';
import { useSignedInSession } from '../auth/session';
import { sessionTexts } from '../auth/texts';
import { passengerMessagesTexts } from '../messages/texts';
import { paths } from '../paths';
import { layoutTexts as texts } from './texts';

const navItems: { to: string; label: string; ability?: Ability }[] = [
  { to: paths.overview, label: texts.overview },
  {
    to: paths.passengerMessages,
    label: passengerMessagesTexts.navLabel,
    ability: 'writePassengerMessages',
  },
  { to: paths.recurringProblems, label: texts.recurringProblems, ability: 'viewRecurringProblems' },
  { to: paths.archive, label: texts.archive, ability: 'searchArchive' },
];

export function AppLayout() {
  const { role, unitType } = useSignedInSession();
  const visibleItems = navItems.filter(
    (item) => !item.ability || can(role, item.ability, unitType),
  );

  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-20 focus:flex focus:min-h-tap focus:items-center focus:rounded focus:bg-surface focus:px-4"
      >
        {texts.skipToContent}
      </a>
      <header className="border-b border-line bg-surface">
        <div className="flex min-h-14 flex-wrap items-center gap-x-4 px-4 py-1 md:min-h-16 md:gap-x-8 md:px-8">
          <Link
            to={paths.overview}
            className="inline-flex min-h-tap items-center text-lg font-bold text-text no-underline"
          >
            {texts.appName}
          </Link>
          {/* The menu and Logga ut move together below Servicelogg when they do not fit beside it. From 360 px
              they share a row. At 320 px Ruttansvarig's three links fill it, and Logga ut wraps to the right. */}
          <div className="flex flex-auto flex-wrap items-center gap-x-1 md:gap-x-8">
            <nav aria-label={texts.mainMenu}>
              <ul className="flex md:gap-2">
                {visibleItems.map((item) => (
                  <li key={item.to} className="flex">
                    <NavLink
                      to={item.to}
                      end
                      className={({ isActive }) =>
                        `inline-flex min-h-tap items-center rounded border px-2 font-bold whitespace-nowrap text-text no-underline md:px-4 ${
                          isActive ? 'border-line-strong bg-bg' : 'border-transparent hover:bg-bg'
                        }`
                      }
                    >
                      {item.label}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </nav>
            <button
              type="button"
              onClick={logOut}
              className="ml-auto inline-flex min-h-tap items-center rounded px-1 font-bold whitespace-nowrap text-text hover:bg-bg md:px-4"
            >
              {sessionTexts.logOut}
            </button>
          </div>
        </div>
      </header>
      <main id="main" tabIndex={-1} className="flex-1 px-4 py-6 outline-none md:px-8">
        <Outlet />
      </main>
    </div>
  );
}
