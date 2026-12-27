import { NavLink, Outlet } from 'react-router';
import { useSession } from '../auth/SessionContext';
import { type Role, can, roles } from '../auth/session';
import { Select } from './Field';

const roleLabels: Record<Role, string> = {
  [roles.officer]: 'Compliance officer',
  [roles.responder]: 'Incident responder',
  [roles.auditor]: 'Auditor',
};

/** The frame around every page: navigation on the left, the user at the bottom. */
export function Layout() {
  const session = useSession();
  return (
    <div className="layout">
      <aside className="sidebar">
        <NavLink to="/" className="brand">
          <img src="/baken.svg" alt="" width="32" height="32" /> Baken
        </NavLink>
        <nav aria-label="Main">
          <NavLink to="/" end>
            Overview
          </NavLink>
          <NavLink to="/incidents">Incidents</NavLink>
          <NavLink to="/assessment">Self-assessment</NavLink>
          <NavLink to="/actions">Action plan</NavLink>
          <NavLink to="/suppliers">Suppliers</NavLink>
          {can.audit(session) && <NavLink to="/audit">Audit trail</NavLink>}
          <NavLink to="/settings">Company profile</NavLink>
        </nav>
        <UserPanel />
      </aside>
      <main>
        <Outlet />
      </main>
    </div>
  );
}

function UserPanel() {
  const session = useSession();
  const role = session.roles[0];
  return (
    <div className="user-panel">
      <strong>{session.userName}</strong>
      {session.switchRole && role ? (
        <Select label="Demo role" value={role} options={roleLabels} onChange={session.switchRole} />
      ) : (
        role && <span>{roleLabels[role]}</span>
      )}
      {session.signOut && <button onClick={session.signOut}>Sign out</button>}
    </div>
  );
}
