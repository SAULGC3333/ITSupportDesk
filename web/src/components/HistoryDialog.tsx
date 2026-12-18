import { useEffect, useState } from "react";
import { api } from "../api/client";
import { errorText, formatDate } from "../format";
import type { HistoryEntry } from "../types";
import { Modal } from "./Modal";

// Muestra la bitácora de un ticket (quién, qué y cuándo), que viene de TicketHistory en el servidor.
export function HistoryDialog({ ticketId, onClose }: { ticketId: number; onClose: () => void }) {
  const [entries, setEntries] = useState<HistoryEntry[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    // `cancelled` evita actualizar el estado si la ventana se cierra antes de que llegue la respuesta.
    let cancelled = false;

    api
      .history(ticketId)
      .then((result) => !cancelled && setEntries(result))
      .catch((e) => !cancelled && setError(errorText(e)));

    return () => {
      cancelled = true;
    };
  }, [ticketId]);

  return (
    <Modal title={`Historial del ticket #${ticketId}`} size="wide" onClose={onClose}>
      {error && <p className="form-error">{error}</p>}
      {!entries && !error && <p className="muted">Cargando…</p>}
      {entries && entries.length === 0 && <p className="muted">No hay movimientos registrados.</p>}

      {entries && entries.length > 0 && (
        <ul className="history-list">
          {entries.map((entry) => (
            <li key={entry.id}>
              <div className="history-head">
                <strong>{entry.action}</strong>
                <span>
                  {entry.displayName ? `${entry.displayName} (${entry.username})` : entry.username}
                </span>
                <small>{formatDate(entry.createdAt)}</small>
              </div>
              <p>{entry.detail}</p>
            </li>
          ))}
        </ul>
      )}

      <div className="modal-actions">
        <button type="button" className="secondary-button" onClick={onClose}>
          Cerrar
        </button>
      </div>
    </Modal>
  );
}
