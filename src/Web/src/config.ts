/** Settings filled in at build time. Without them the app talks to a local API as a demo user. */
export const config = {
  apiUrl: (import.meta.env['VITE_API_URL'] as string | undefined) ?? '',
  entraClientId: import.meta.env['VITE_ENTRA_CLIENT_ID'] as string | undefined,
  apiScope: import.meta.env['VITE_API_SCOPE'] as string | undefined,
};
