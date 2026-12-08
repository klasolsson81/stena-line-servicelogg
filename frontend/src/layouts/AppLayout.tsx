import { Link, NavLink, Outlet } from 'react-router';
import { paths } from '../paths';

const navItems = [
  { to: paths.overview, label: 'Översikt' },
  { to: paths.recurringProblems, label: 'Topp fem' },
  { to: paths.archive, label: 'Arkiv' },
];

export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-20 focus:bg-bg focus:p-2"
      >
        Hoppa till innehållet
      </a>
      <header className="border-b border-line">
        <div className="flex min-h-14 items-stretch gap-x-4 px-4 md:gap-x-8 md:px-8">
          <Link
            to={paths.overview}
            className="inline-flex items-center font-bold text-text no-underline"
          >
            Servicelogg
          </Link>
          <nav aria-label="Huvudmeny" className="flex">
            <ul className="flex">
              {navItems.map((item) => (
                <li key={item.to} className="flex">
                  <NavLink
                    to={item.to}
                    end
                    className={({ isActive }) =>
                      `inline-flex min-h-tap items-center border-b-3 px-2 font-medium no-underline md:px-3 ${
                        isActive
                          ? 'border-accent text-text'
                          : 'border-transparent text-text-muted hover:text-text'
                      }`
                    }
                  >
                    {item.label}
                  </NavLink>
                </li>
              ))}
            </ul>
          </nav>
        </div>
      </header>
      <main id="main" tabIndex={-1} className="flex-1 px-4 py-6 outline-none md:px-8">
        <Outlet />
      </main>
    </div>
  );
}
