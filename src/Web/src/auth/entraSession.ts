import {
  type AccountInfo,
  type IPublicClientApplication,
  InteractionRequiredAuthError,
  createStandardPublicClientApplication,
} from '@azure/msal-browser';
import type { Role, Session } from './session';

/**
 * Signs the user in with Microsoft Entra ID. Returns null while the browser
 * is on its way to the sign-in page.
 */
export async function createEntraSession(clientId: string, scope: string): Promise<Session | null> {
  const msal = await createStandardPublicClientApplication({
    auth: {
      clientId,
      authority: 'https://login.microsoftonline.com/organizations',
      redirectUri: window.location.origin,
    },
    // Tokens disappear with the tab and are never shared with other tabs.
    cache: { cacheLocation: 'sessionStorage' },
  });

  const result = await msal.handleRedirectPromise();
  const account = result?.account ?? msal.getAllAccounts()[0];
  if (!account) {
    await msal.loginRedirect({ scopes: [scope] });
    return null;
  }

  return {
    userName: account.name ?? account.username,
    roles: (account.idTokenClaims?.roles ?? []) as Role[],
    authHeaders: async () => ({ Authorization: `Bearer ${await getToken(msal, account, scope)}` }),
    signOut: () => void msal.logoutRedirect({ account }),
  };
}

async function getToken(msal: IPublicClientApplication, account: AccountInfo, scope: string) {
  try {
    return (await msal.acquireTokenSilent({ account, scopes: [scope] })).accessToken;
  } catch (error) {
    if (error instanceof InteractionRequiredAuthError) {
      await msal.acquireTokenRedirect({ account, scopes: [scope] });
    }
    throw error;
  }
}
