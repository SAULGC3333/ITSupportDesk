import { useCallback, useEffect, useId, useState, type FormEvent } from "react";
import { api } from "../api/client";
import { useMeta } from "../context/Meta";
import { useToasts } from "../context/Toasts";
import { errorText, formatDate } from "../format";
import type { NewUserInput, UserRow } from "../types";
import { ConfirmDialog } from "./ConfirmDialog";

// Este código se conecta con /api/users (UserEndpoints.cs). Dashboard.tsx solo lo monta si el
// usuario es Administrador, y aun así el servidor rechazaría a cualquier otro rol.
const EMPTY_USER: NewUserInput = { username: "", displayName: "", password: "", role: "Técnico" };

// Gestión de usuarios: solo se monta para el Administrador
export function UsersPanel({ currentUsername }: { currentUsername: string }) {
  const meta = useMeta();
  const { notify } = useToasts();
  const id = useId();

  const [users, setUsers] = useState<UserRow[]>([]);
  const [form, setForm] = useState<NewUserInput>(EMPTY_USER);
  const [saving, setSaving] = useState(false);
  // Usuario pendiente de confirmar para eliminar (null = no hay cuadro abierto)
  const [toDelete, setToDelete] = useState<UserRow | null>(null);

  const load = useCallback(async () => {
    try {
      setUsers(await api.listUsers());
    } catch (error) {
      notify(errorText(error), "error");
    }
  }, [notify]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleCreate(event: FormEvent) {
    event.preventDefault();
    setSaving(true);

    try {
      await api.createUser({
        ...form,
        username: form.username.trim(),
        displayName: form.displayName.trim(),
      });

      notify(`Usuario «${form.username.trim()}» creado.`);
      setForm(EMPTY_USER);
      await load();
    } catch (error) {
      notify(errorText(error), "error");
    } finally {
      setSaving(false);
    }
  }

  async function confirmDelete() {
    if (!toDelete) return;
    const user = toDelete;
    setToDelete(null);

    try {
      await api.deleteUser(user.id);
      notify(`Usuario «${user.username}» eliminado.`);
      await load();
    } catch (error) {
      notify(errorText(error), "error");
    }
  }

  return (
    <section className="panel" id="users">
      <h2>Gestión de usuarios</h2>

      <form onSubmit={handleCreate}>
        <div className="form-grid">
          <div>
            <label htmlFor={`${id}-username`}>Usuario</label>
            <input
              id={`${id}-username`}
              required
              minLength={3}
              maxLength={30}
              autoComplete="off"
              placeholder="Ej. maria.lopez"
              value={form.username}
              onChange={(e) => setForm({ ...form, username: e.target.value })}
            />
          </div>

          <div>
            <label htmlFor={`${id}-name`}>Nombre completo</label>
            <input
              id={`${id}-name`}
              required
              maxLength={60}
              autoComplete="off"
              placeholder="Ej. María López"
              value={form.displayName}
              onChange={(e) => setForm({ ...form, displayName: e.target.value })}
            />
          </div>

          <div>
            <label htmlFor={`${id}-password`}>Contraseña (mínimo 8 caracteres)</label>
            <input
              id={`${id}-password`}
              type="password"
              required
              minLength={8}
              maxLength={100}
              autoComplete="new-password"
              value={form.password}
              onChange={(e) => setForm({ ...form, password: e.target.value })}
            />
          </div>

          <div>
            <label htmlFor={`${id}-role`}>Rol</label>
            <select
              id={`${id}-role`}
              value={form.role}
              onChange={(e) => setForm({ ...form, role: e.target.value })}
            >
              {meta.roles.map((role) => (
                <option key={role}>{role}</option>
              ))}
            </select>
          </div>
        </div>

        <button type="submit" disabled={saving}>
          + Crear usuario
        </button>
      </form>

      <div className="table-container users-table">
        <table>
          <thead>
            <tr>
              <th>Usuario</th>
              <th>Nombre</th>
              <th>Rol</th>
              <th>Creado</th>
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>{user.username}</td>
                <td>{user.displayName}</td>
                <td>{user.role}</td>
                <td>{formatDate(user.createdAt)}</td>
                <td className="actions">
                  {user.username === currentUsername ? (
                    <small>Tu cuenta</small>
                  ) : (
                    <button type="button" className="delete-button" onClick={() => setToDelete(user)}>
                      Eliminar
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {toDelete && (
        <ConfirmDialog
          message={`¿Eliminar al usuario «${toDelete.username}»? No podrá volver a iniciar sesión.`}
          onConfirm={confirmDelete}
          onCancel={() => setToDelete(null)}
        />
      )}
    </section>
  );
}
