import { useMeta } from "../context/Meta";
import { formatDate, slug } from "../format";
import type { Ticket } from "../types";

interface TicketTableProps {
  tickets: Ticket[];
  isAdmin: boolean;
  onStatusChange: (ticket: Ticket, status: string) => void;
  onEdit: (ticket: Ticket) => void;
  onHistory: (ticket: Ticket) => void;
  onDelete: (ticket: Ticket) => void;
}

// Tabla de tickets. Solo dibuja: cada acción (editar, historial, eliminar, cambiar estado)
// se la avisa a Dashboard.tsx mediante las funciones recibidas por props.
// Todo el contenido de los tickets se muestra como texto: React escapa el HTML,
// así que un "<script>" escrito en un ticket se ve literal y no se ejecuta.
export function TicketTable({ tickets, isAdmin, onStatusChange, onEdit, onHistory, onDelete }: TicketTableProps) {
  const meta = useMeta();

  return (
    <div className="table-container">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>Solicitante</th>
            <th>Asunto</th>
            <th>Prioridad</th>
            <th>Estado</th>
            <th>Última modificación</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          {tickets.map((ticket) => (
            <tr key={ticket.id}>
              <td>#{ticket.id}</td>
              <td>{ticket.requester}</td>
              <td>{ticket.title}</td>
              <td>
                <span className={`badge badge-${slug(ticket.priority)}`}>{ticket.priority}</span>
              </td>
              <td>
                <select
                  className="status-select"
                  aria-label={`Estado del ticket #${ticket.id}`}
                  value={ticket.status}
                  onChange={(e) => onStatusChange(ticket, e.target.value)}
                >
                  {meta.statuses.map((status) => (
                    <option key={status}>{status}</option>
                  ))}
                </select>
              </td>
              <td className="modified">
                <div>{ticket.updatedBy || ticket.createdBy || "—"}</div>
                <small>{formatDate(ticket.updatedAt ?? ticket.createdAt)}</small>
              </td>
              <td className="actions">
                <button type="button" className="edit-button" onClick={() => onEdit(ticket)}>
                  Editar
                </button>
                <button type="button" className="history-button" onClick={() => onHistory(ticket)}>
                  Historial
                </button>
                {/* Solo el Administrador puede eliminar (el servidor también lo exige) */}
                {isAdmin && (
                  <button type="button" className="delete-button" onClick={() => onDelete(ticket)}>
                    Eliminar
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
