import type { RouteObject } from 'react-router';
import { AppLayout } from './layouts/AppLayout';
import { ArchivePage } from './pages/ArchivePage';
import { CloseProblemPage } from './pages/CloseProblemPage';
import { ErrorPage } from './pages/ErrorPage';
import { HandoverNotePage } from './pages/HandoverNotePage';
import { LoginPage } from './pages/LoginPage';
import { LogProblemPage } from './pages/LogProblemPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { OverviewPage } from './pages/OverviewPage';
import { ProblemPage } from './pages/ProblemPage';
import { RecurringProblemsPage } from './pages/RecurringProblemsPage';
import { paths } from './paths';

export const routes: RouteObject[] = [
  {
    errorElement: <ErrorPage />,
    children: [
      { path: paths.login, element: <LoginPage /> },
      {
        element: <AppLayout />,
        children: [
          { path: paths.overview, element: <OverviewPage /> },
          { path: paths.logProblem, element: <LogProblemPage /> },
          { path: paths.problem(':id'), element: <ProblemPage /> },
          { path: paths.closeProblem(':id'), element: <CloseProblemPage /> },
          { path: paths.newHandoverNote, element: <HandoverNotePage /> },
          { path: paths.recurringProblems, element: <RecurringProblemsPage /> },
          { path: paths.archive, element: <ArchivePage /> },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
];
