import { Navigate, Outlet } from 'react-router';
import { paths } from '../paths';
import { useSession } from './session';

// Sends the user to the login page when there is no session: before logging in, after logging out,
// after a 401 and after a reload of the page.
export function RequireSession() {
  return useSession() ? <Outlet /> : <Navigate to={paths.login} replace />;
}
