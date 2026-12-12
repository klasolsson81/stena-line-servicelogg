import type { RouteObject } from 'react-router';
import { RequireRole } from './auth/RequireRole';
import { RequireSession } from './auth/RequireSession';
import { AppLayout } from './layouts/AppLayout';
import { ArchivePage } from './pages/ArchivePage';
import { CloseProblemPage } from './pages/CloseProblemPage';
import { ErrorPage } from './pages/ErrorPage';
import { HandoverNotePage } from './pages/HandoverNotePage';
import { LoginPage } from './pages/LoginPage';
import { LogProblemPage } from './pages/LogProblemPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { OverviewPage } from './pages/OverviewPage';
import { PassengerMessagesPage } from './pages/PassengerMessagesPage';
import { ProblemPage } from './pages/ProblemPage';
import { PublicDeparturesPage } from './pages/PublicDeparturesPage';
import { RecurringProblemsPage } from './pages/RecurringProblemsPage';
import { paths } from './paths';

export const routes: RouteObject[] = [
  {
    errorElement: <ErrorPage />,
    children: [
      { path: paths.login, element: <LoginPage /> },
      // V-10 is open without an account, so it is outside RequireSession (UC-6).
      { path: paths.publicDepartures, element: <PublicDeparturesPage /> },
      { path: paths.publicDeparture(':departureId'), element: <PublicDeparturesPage /> },
      {
        element: <RequireSession />,
        children: [
          {
            element: <AppLayout />,
            children: [
              { path: paths.overview, element: <OverviewPage /> },
              {
                path: paths.logProblem,
                element: (
                  <RequireRole ability="logProblem">
                    <LogProblemPage />
                  </RequireRole>
                ),
              },
              { path: paths.problem(':id'), element: <ProblemPage /> },
              {
                path: paths.closeProblem(':id'),
                element: (
                  <RequireRole ability="closeProblem">
                    <CloseProblemPage />
                  </RequireRole>
                ),
              },
              {
                path: paths.newHandoverNote,
                element: (
                  <RequireRole ability="writeHandoverNote">
                    <HandoverNotePage />
                  </RequireRole>
                ),
              },
              {
                path: paths.recurringProblems,
                element: (
                  <RequireRole ability="viewRecurringProblems">
                    <RecurringProblemsPage />
                  </RequireRole>
                ),
              },
              {
                path: paths.archive,
                element: (
                  <RequireRole ability="searchArchive">
                    <ArchivePage />
                  </RequireRole>
                ),
              },
              {
                path: paths.passengerMessages,
                element: (
                  <RequireRole ability="writePassengerMessages">
                    <PassengerMessagesPage />
                  </RequireRole>
                ),
              },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
];
