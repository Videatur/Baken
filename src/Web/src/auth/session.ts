export const roles = {
  officer: 'Compliance.Officer',
  responder: 'Incident.Responder',
  auditor: 'Compliance.Auditor',
} as const;

export type Role = (typeof roles)[keyof typeof roles];

/**
 * Who is signed in and how to prove it to the API. There are two implementations:
 * Microsoft Entra ID for real use and a demo user for a laptop.
 */
export interface Session {
  userName: string;
  roles: readonly Role[];
  /** Headers that go along with every API call. */
  authHeaders(): Promise<Record<string, string>>;
  /** Only in the demo: continue as someone with another role. */
  switchRole?: (role: Role) => void;
  signOut?: () => void;
}

/**
 * What the user may do. This only decides which buttons are shown:
 * the API checks every call again.
 */
export const can = {
  handleIncidents: (session: Session) => hasAny(session, roles.officer, roles.responder),
  manageCompliance: (session: Session) => hasAny(session, roles.officer),
  audit: (session: Session) => hasAny(session, roles.officer, roles.auditor),
};

function hasAny(session: Session, ...allowed: Role[]) {
  return allowed.some((role) => session.roles.includes(role));
}
