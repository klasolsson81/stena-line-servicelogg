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
        className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-20 focus:flex focus:min-h-tap focus:items-center focus:rounded focus:bg-surface focus:px-4"
      >
        Hoppa till innehållet
      </a>
      <header className="border-b border-line bg-surface">
        <div className="flex min-h-14 flex-wrap items-center gap-x-4 px-4 py-1 md:min-h-16 md:gap-x-8 md:px-8">
          <Link
            to={paths.overview}
            className="inline-flex min-h-tap items-center text-lg font-bold text-text no-underline"
          >
            Servicelogg
          </Link>
          <nav aria-label="Huvudmeny">
            <ul className="flex gap-1 md:gap-2">
              {navItems.map((item) => (
                <li key={item.to} className="flex">
                  <NavLink
                    to={item.to}
                    end
                    className={({ isActive }) =>
                      `inline-flex min-h-tap items-center rounded border px-3 font-bold text-text no-underline md:px-4 ${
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
        </div>
      </header>
      <main id="main" tabIndex={-1} className="flex-1 px-4 py-6 outline-none md:px-8">
        <Outlet />
      </main>
    </div>
  );
}
