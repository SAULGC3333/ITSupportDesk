import { useState, type FormEvent } from "react";
import { api } from "../api/client";
import { useMeta } from "../context/Meta";
import { useToasts } from "../context/Toasts";
import { errorText } from "../format";
import type { TicketInput } from "../types";
import { TicketFields } from "./TicketFields";

// Valores iniciales de un formulario vacío.
export function emptyTicket(defaultPriority: string, defaultCategory: string): TicketInput {
  return { requester: "", title: "", category: defaultCategory, priority: defaultPriority, description: "" };
}

// Formulario "Registrar solicitud". Al guardar llama a api.createTicket (POST /api/tickets)
// y avisa a Dashboard con onCreated para que recargue la lista y las estadísticas.
export function TicketForm({ onCreated }: { onCreated: () => void }) {
  const meta = useMeta();
  const { notify } = useToasts();

  const blank = () =>
    emptyTicket(meta.priorities.includes("Media") ? "Media" : meta.priorities[0], meta.categories[0]);

  const [ticket, setTicket] = useState<TicketInput>(blank);
  const [saving, setSaving] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setSaving(true);

    try {
      await api.createTicket({
        ...ticket,
        requester: ticket.requester.trim(),
        title: ticket.title.trim(),
        description: ticket.description.trim(),
      });

      setTicket(blank());
      notify("Ticket creado.");
      onCreated();
    } catch (error) {
      notify(errorText(error), "error");
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="panel">
      <h2>Registrar solicitud</h2>

      <form onSubmit={handleSubmit}>
        <TicketFields value={ticket} onChange={(patch) => setTicket((t) => ({ ...t, ...patch }))} />

        <button type="submit" disabled={saving}>
          + Crear ticket
        </button>
      </form>
    </section>
  );
}
