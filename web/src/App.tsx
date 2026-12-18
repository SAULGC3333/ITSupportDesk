import { useCallback, useEffect, useState } from "react";
import { api, setUnauthorizedHandler } from "./api/client";
import { MetaProvider } from "./context/Meta";
import { ToastProvider } from "./context/Toasts";
import { Dashboard } from "./pages/Dashboard";
import { LoginPage } from "./pages/LoginPage";
import type { CurrentUser, Meta } from "./types";

// APP.TSX: decide qué ve la persona: el login o el panel. Es la dueña de la sesión
// (usuario + valores permitidos) y se conecta con api/client.ts para preguntarle al servidor
// si hay una cookie de sesión válida.
interface Session {
  user: CurrentUser;
  meta: Meta;
}

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [checking, setChecking] = useState(true);

  // Este pedazo de código se ejecuta después de un login correcto (o al recuperar una sesión):
  // primero descarga los valores permitidos (/api/meta) y luego guarda todo junto.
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

  // Mientras se pregunta al servidor no se dibuja nada, para que no parpadee el login
  // a quien ya tiene sesión abierta.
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
