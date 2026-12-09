import { useCallback, useEffect, useRef, useState } from "react";
import { api } from "../api/client";
import { ConfirmDialog } from "../components/ConfirmDialog";
import { EditTicketDialog } from "../components/EditTicketDialog";
import { HistoryDialog } from "../components/HistoryDialog";
import { Pagination } from "../components/Pagination";
import { StatsCards } from "../components/StatsCards";
import { TicketForm } from "../components/TicketForm";
import { TicketTable } from "../components/TicketTable";
import { UsersPanel } from "../components/UsersPanel";
import { useMeta } from "../context/Meta";
import { useToasts } from "../context/Toasts";
import { errorText } from "../format";
import { useDebounce } from "../hooks/useDebounce";
import type { CurrentUser, Ticket, TicketPage, TicketQuery } from "../types";

interface DashboardProps {
  user: CurrentUser;
  onLogout: () => void;
}

const INITIAL_QUERY: TicketQuery = { page: 1, pageSize: 10, search: "", status: "", priority: "" };

export function Dashboard({ user, onLogout }: DashboardProps) {
  const isAdmin = user.role === "Administrador";
  const meta = useMeta();
  const { notify } = useToasts();

  const [query, setQuery] = useState<TicketQuery>(INITIAL_QUERY);
  const search = useDebounce(query.search, 300);
  const [data, setData] = useState<TicketPage | null>(null);

  const [editing, setEditing] = useState<Ticket | null>(null);
  const [historyOf, setHistoryOf] = useState<number | null>(null);
  const [deleting, setDeleting] = useState<Ticket | null>(null);

  // Si se lanzan varias consultas seguidas, solo cuenta la última
  const latestRequest = useRef(0);

  const load = useCallback(async () => {
    const requestId = ++latestRequest.current;

    try {
      const result = await api.listTickets({ ...query, search });
      if (requestId !== latestRequest.current) return;

      setData(result);

      // El servidor ajusta la página (p. ej. al borrar el último ticket de la última página)
      if (result.page !== query.page) setQuery((q) => ({ ...q, page: result.page }));
    } catch (error) {
      if (requestId === latestRequest.current) notify(errorText(error), "error");
    }
  }, [query.page, query.pageSize, query.status, query.priority, search, notify]);

  useEffect(() => {
    void load();
  }, [load]);

  // Cualquier filtro vuelve a la primera página
  function changeFilters(patch: Partial<TicketQuery>) {
    setQuery((q) => ({ ...q, ...patch, page: 1 }));
  }

  async function changeStatus(ticket: Ticket, status: string) {
    try {
      await api.updateStatus(ticket.id, status);
      notify(`Ticket #${ticket.id}: estado cambiado a «${status}».`);
    } catch (error) {
      notify(errorText(error), "error");
    }

    await load(); // en ambos casos se vuelve a mostrar el estado real
  }

  async function confirmDelete() {
    if (!deleting) return;
    const ticket = deleting;
    setDeleting(null);

    try {
      await api.deleteTicket(ticket.id);
      notify(`Ticket #${ticket.id} eliminado.`);
      await load();
    } catch (error) {
      notify(errorText(error), "error");
    }
  }

  async function handleLogout() {
    try {
      await api.logout();
    } finally {
      onLogout();
    }
  }

  const hasFilters = Boolean(query.search.trim() || query.status || query.priority);

  return (
    <>
      <aside className="sidebar">
        <h2>IT Support Desk</h2>
        <p className="subtitle">Centro de soporte</p>

        <nav>
          <a href="#top" className="active">▦ Dashboard</a>
          <a href="#tickets">▤ Tickets</a>
          {isAdmin && <a href="#users">◉ Usuarios</a>}
        </nav>

        <div className="sidebar-footer">
          Sistema de gestión
          <br />
          Versión 2.0
        </div>
      </aside>

      <main className="main-content" id="top">
        <header>
          <div>
            <h1>Panel de soporte</h1>
            <p>Administra las solicitudes de soporte técnico.</p>
          </div>

          <div className="admin">
            <span>
              {user.displayName} ({user.role})
            </span>
            <button type="button" className="logout-button" onClick={handleLogout}>
              Cerrar sesión
            </button>
          </div>
        </header>

        <StatsCards stats={data?.stats} />

        <TicketForm onCreated={load} />

        <section className="panel" id="tickets">
          <h2>Solicitudes registradas</h2>

          <div className="filters">
            <input
              type="search"
              aria-label="Buscar ticket o solicitante"
              placeholder="Buscar por número, asunto o solicitante..."
              value={query.search}
              onChange={(e) => changeFilters({ search: e.target.value })}
            />

            <select
              aria-label="Filtrar por estado"
              value={query.status}
              onChange={(e) => changeFilters({ status: e.target.value })}
            >
              <option value="">Todos los estados</option>
              {meta.statuses.map((status) => (
                <option key={status}>{status}</option>
              ))}
            </select>

            <select
              aria-label="Filtrar por prioridad"
              value={query.priority}
              onChange={(e) => changeFilters({ priority: e.target.value })}
            >
              <option value="">Todas las prioridades</option>
              {meta.priorities.map((priority) => (
                <option key={priority}>{priority}</option>
              ))}
            </select>
          </div>

          {!data && <p className="empty-message">Cargando tickets…</p>}

          {data && data.items.length > 0 && (
            <TicketTable
              tickets={data.items}
              isAdmin={isAdmin}
              onStatusChange={changeStatus}
              onEdit={setEditing}
              onHistory={(ticket) => setHistoryOf(ticket.id)}
              onDelete={setDeleting}
            />
          )}

          {data && data.total === 0 && (
            <p className="empty-message">
              {hasFilters
                ? "Ningún ticket coincide con la búsqueda."
                : "Todavía no hay tickets registrados."}
            </p>
          )}

          {data && (
            <Pagination
              page={data.page}
              pageSize={data.pageSize}
              total={data.total}
              totalPages={data.totalPages}
              onPageChange={(page) => setQuery((q) => ({ ...q, page }))}
              onPageSizeChange={(pageSize) => setQuery((q) => ({ ...q, pageSize, page: 1 }))}
            />
          )}
        </section>

        {isAdmin && <UsersPanel currentUsername={user.username} />}
      </main>

      {editing && <EditTicketDialog ticket={editing} onClose={() => setEditing(null)} onSaved={load} />}
      {historyOf !== null && <HistoryDialog ticketId={historyOf} onClose={() => setHistoryOf(null)} />}
      {deleting && (
        <ConfirmDialog
          message={`¿Eliminar el ticket #${deleting.id} «${deleting.title}»? El historial se conservará.`}
          onConfirm={confirmDelete}
          onCancel={() => setDeleting(null)}
        />
      )}
    </>
  );
}
