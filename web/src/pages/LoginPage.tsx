import { useState, type FormEvent } from "react";
import { api } from "../api/client";
import { errorText } from "../format";
import type { CurrentUser } from "../types";

// Pantalla de inicio de sesión. Llama a api.login (POST /api/auth/login, AuthEndpoints.cs);
// si sale bien avisa a App.tsx con onLoggedIn y App cambia al panel. Los mensajes de error
// (credenciales malas o bloqueo por intentos) vienen tal cual del servidor.
export function LoginPage({ onLoggedIn }: { onLoggedIn: (user: CurrentUser) => void }) {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    setBusy(true);

    try {
      onLoggedIn(await api.login(username.trim(), password));
    } catch (e) {
      // Se borra la contraseña tras un fallo, como hacen los formularios de login serios.
      setError(errorText(e));
      setPassword("");
      setBusy(false);
    }
  }

  return (
    <div className="login-page">
      <main className="login-card">
        <h1>IT Support Desk</h1>
        <p className="subtitle">Inicia sesión para administrar los tickets.</p>

        <form onSubmit={handleSubmit}>
          <label htmlFor="username">Usuario</label>
          <input
            id="username"
            required
            maxLength={50}
            autoComplete="username"
            autoFocus
            value={username}
            onChange={(e) => setUsername(e.target.value)}
          />

          <label htmlFor="password">Contraseña</label>
          <input
            id="password"
            type="password"
            required
            maxLength={100}
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />

          {error && (
            <p className="form-error" role="alert">
              {error}
            </p>
          )}

          <button type="submit" disabled={busy}>
            Iniciar sesión
          </button>
        </form>
      </main>
    </div>
  );
}
