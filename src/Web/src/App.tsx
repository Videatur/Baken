import { type ReactNode, useEffect, useState } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { SessionContext } from './auth/SessionContext';
import { createSession } from './auth/createSession';
import type { Session } from './auth/session';
import { ErrorMessage } from './components/ErrorMessage';
import { Layout } from './components/Layout';
import { SettingsPage } from './pages/SettingsPage';

export function App() {
  return (
    <Routes>
      <Route
        element={
          <SignedIn>
            <Layout />
          </SignedIn>
        }
      >
        <Route path="/settings" element={<SettingsPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

/** Signs in first and then shows its content. */
function SignedIn({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [error, setError] = useState<Error | null>(null);

  useEffect(() => {
    createSession().then(setSession, setError);
  }, []);

  if (error) return <ErrorMessage error={error} />;
  return session && <SessionContext value={session}>{children}</SessionContext>;
}
