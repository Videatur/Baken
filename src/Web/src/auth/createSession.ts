import { config } from '../config';
import { createDemoSession } from './demoSession';
import type { Session } from './session';

/** Entra ID when it is configured, the demo user otherwise. MSAL is only downloaded when it is needed. */
export async function createSession(): Promise<Session | null> {
  if (config.entraClientId && config.apiScope) {
    const { createEntraSession } = await import('./entraSession');
    return createEntraSession(config.entraClientId, config.apiScope);
  }
  return createDemoSession();
}
