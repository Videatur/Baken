import { type Role, type Session, roles } from './session';

const storageKey = 'baken-demo-role';

const names: Record<Role, string> = {
  [roles.officer]: 'An Peeters',
  [roles.responder]: 'Karim Benali',
  [roles.auditor]: 'Sophie Lambert',
};

/** The API accepts this only in Development, see DemoAuthenticationHandler. */
export function createDemoSession(): Session {
  const role = readRole();
  return {
    userName: names[role],
    roles: [role],
    authHeaders: () => Promise.resolve({ 'X-Demo-Role': role }),
    switchRole(next) {
      sessionStorage.setItem(storageKey, next);
      // Start clean, so nothing loaded for the previous role stays on the screen.
      window.location.assign('/');
    },
  };
}

function readRole(): Role {
  const stored = sessionStorage.getItem(storageKey);
  return Object.values(roles).find((role) => role === stored) ?? roles.officer;
}
