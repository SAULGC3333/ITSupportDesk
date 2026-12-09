import { useCallback, useEffect, useState } from "react";
import { api, setUnauthorizedHandler } from "./api/client";
import { MetaProvider } from "./context/Meta";
import { ToastProvider } from "./context/Toasts";
import { Dashboard } from "./pages/Dashboard";
import { LoginPage } from "./pages/LoginPage";
import type { CurrentUser, Meta } from "./types";

interface Session {
  user: CurrentUser;
  meta: Meta;
}

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [checking, setChecking] = useState(true);

  const startSession = useCallback(async (user: CurrentUser) => {
    const meta = await api.meta();
    setSession({ user, meta });
  }, []);

  // Si el servidor responde 401 en cualquier llamada, se vuelve al login
  useEffect(() => {
    setUnauthorizedHandler(() => setSession(null));
  }, []);

  // Al abrir la página, recupera la sesión si la cookie sigue vigente
  useEffect(() => {
    api
      .me()
      .then(startSession)
      .catch(() => setSession(null))
      .finally(() => setChecking(false));
  }, [startSession]);

  if (checking) return null;

  return (
    <ToastProvider>
      {session ? (
        <MetaProvider meta={session.meta}>
          <Dashboard user={session.user} onLogout={() => setSession(null)} />
        </MetaProvider>
      ) : (
        <LoginPage onLoggedIn={startSession} />
      )}
    </ToastProvider>
  );
}
