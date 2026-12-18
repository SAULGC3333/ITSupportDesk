import { useState, type FormEvent } from "react";
import { api } from "../api/client";
import { useToasts } from "../context/Toasts";
import { errorText } from "../format";
import type { Ticket, TicketInput } from "../types";
import { Modal } from "./Modal";
import { TicketFields } from "./TicketFields";

interface EditTicketDialogProps {
  ticket: Ticket;
  onClose: () => void;
  onSaved: () => void;
}

// Ventana para editar un ticket existente. Parte de una copia de los datos del ticket, y al
// guardar llama a api.updateTicket (PUT /api/tickets/{id}); el servidor registra qué campos
// cambiaron en el historial.
export function EditTicketDialog({ ticket, onClose, onSaved }: EditTicketDialogProps) {
  const { notify } = useToasts();
  const [value, setValue] = useState<TicketInput>({
    requester: ticket.requester,
    title: ticket.title,
    category: ticket.category,
    priority: ticket.priority,
    description: ticket.description,
  });
  const [saving, setSaving] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setSaving(true);

    try {
      await api.updateTicket(ticket.id, {
        ...value,
        requester: value.requester.trim(),
        title: value.title.trim(),
        description: value.description.trim(),
      });

      notify(`Ticket #${ticket.id} actualizado.`);
      onSaved();
      onClose();
    } catch (error) {
      notify(errorText(error), "error");
      setSaving(false);
    }
  }

  return (
    <Modal title={`Editar ticket #${ticket.id}`} onClose={onClose}>
      <form onSubmit={handleSubmit}>
        <TicketFields value={value} onChange={(patch) => setValue((v) => ({ ...v, ...patch }))} />

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onClose}>
            Cancelar
          </button>
          <button type="submit" disabled={saving}>
            Guardar cambios
          </button>
        </div>
      </form>
    </Modal>
  );
}
