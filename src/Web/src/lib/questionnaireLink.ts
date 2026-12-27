export interface QuestionnaireLink {
  tenantId: string;
  token: string;
}

/**
 * Reads "#tenant/token". The secret is behind the # because browsers never send that part to a server,
 * so it doesn't end up in access logs.
 */
export function parseQuestionnaireLink(hash: string): QuestionnaireLink | null {
  const [tenantId, token] = hash.replace(/^#/, '').split('/');
  return tenantId && token ? { tenantId, token } : null;
}
