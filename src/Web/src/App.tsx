import { type ReactNode, useEffect, useState } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { SessionContext } from './auth/SessionContext';
import { createSession } from './auth/createSession';
import type { Session } from './auth/session';
import { ErrorMessage } from './components/ErrorMessage';
import { Layout } from './components/Layout';
import { ActionsPage } from './pages/ActionsPage';
import { AssessmentPage } from './pages/AssessmentPage';
import { AuditPage } from './pages/AuditPage';
import { DashboardPage } from './pages/DashboardPage';
import { IncidentPage } from './pages/IncidentPage';
import { IncidentsPage } from './pages/IncidentsPage';
import { QuestionnairePage } from './pages/QuestionnairePage';
import { SettingsPage } from './pages/SettingsPage';
import { SuppliersPage } from './pages/SuppliersPage';

export function App() {
  return (
    <Routes>
      {/* Suppliers have no account, so this page is outside the part that signs in. */}
      <Route path="/questionnaire" element={<QuestionnairePage />} />
      <Route
        element={
          <SignedIn>
            <Layout />
          </SignedIn>
        }
      >
        <Route index element={<DashboardPage />} />
        <Route path="/incidents" element={<IncidentsPage />} />
        <Route path="/incidents/:id" element={<IncidentPage />} />
        <Route path="/assessment" element={<AssessmentPage />} />
        <Route path="/actions" element={<ActionsPage />} />
        <Route path="/suppliers" element={<SuppliersPage />} />
        <Route path="/audit" element={<AuditPage />} />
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
