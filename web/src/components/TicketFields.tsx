import { useId } from "react";
import { useMeta } from "../context/Meta";
import type { TicketInput } from "../types";

interface TicketFieldsProps {
  value: TicketInput;
  onChange: (patch: Partial<TicketInput>) => void;
}

// Este componente es un buen ejemplo de reutilización: el mismo bloque de campos lo usan
// TicketForm.tsx (crear) y EditTicketDialog.tsx (editar). Los desplegables vienen de useMeta().
// Los maxLength coinciden con los límites de TicketValidator.cs en el servidor.
// Campos del ticket, compartidos por el formulario de alta y la ventana de edición
export function TicketFields({ value, onChange }: TicketFieldsProps) {
  const meta = useMeta();
  const id = useId();

  return (
    <>
      <div className="form-grid">
        <div>
          <label htmlFor={`${id}-requester`}>Nombre del solicitante</label>
          <input
            id={`${id}-requester`}
            required
            maxLength={100}
            placeholder="Ej. Juan Pérez"
            value={value.requester}
            onChange={(e) => onChange({ requester: e.target.value })}
          />
        </div>

        <div>
          <label htmlFor={`${id}-title`}>Asunto</label>
          <input
            id={`${id}-title`}
            required
            maxLength={100}
            placeholder="Ej. Computadora no enciende"
            value={value.title}
            onChange={(e) => onChange({ title: e.target.value })}
          />
        </div>

        <div>
          <label htmlFor={`${id}-category`}>Categoría</label>
          <select
            id={`${id}-category`}
            value={value.category}
            onChange={(e) => onChange({ category: e.target.value })}
          >
            {meta.categories.map((category) => (
              <option key={category}>{category}</option>
            ))}
          </select>
        </div>

        <div>
          <label htmlFor={`${id}-priority`}>Prioridad</label>
          <select
            id={`${id}-priority`}
            value={value.priority}
            onChange={(e) => onChange({ priority: e.target.value })}
          >
            {meta.priorities.map((priority) => (
              <option key={priority}>{priority}</option>
            ))}
          </select>
        </div>
      </div>

      <label htmlFor={`${id}-description`}>Descripción del problema</label>
      <textarea
        id={`${id}-description`}
        rows={3}
        maxLength={500}
        placeholder="Describe el problema..."
        value={value.description}
        onChange={(e) => onChange({ description: e.target.value })}
      />
    </>
  );
}
