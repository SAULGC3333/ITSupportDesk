import { useEffect, useId, useRef, type ReactNode } from "react";

// Base de todas las ventanas emergentes (editar, historial, confirmar). Este código se conecta
// con EditTicketDialog, HistoryDialog y ConfirmDialog, que solo ponen su contenido adentro.
interface ModalProps {
  title: string;
  onClose: () => void;
  size?: "small" | "medium" | "wide";
  children: ReactNode;
}

// Ventana modal sobre el elemento nativo <dialog>: el navegador se encarga
// del foco, de Esc y de bloquear el resto de la página.
export function Modal({ title, onClose, size = "medium", children }: ModalProps) {
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current;
    // showModal() es lo que abre el <dialog> en modo modal (fondo oscuro y foco atrapado).
    if (dialog && !dialog.open) dialog.showModal();
  }, []);

  return (
    <dialog
      ref={ref}
      className={`modal modal-${size}`}
      aria-labelledby={titleId}
      onClose={onClose}
      onClick={(event) => {
        // Clic en el fondo oscuro (el propio <dialog>), no dentro del contenido
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <div className="modal-body">
        <h2 id={titleId}>{title}</h2>
        {children}
      </div>
    </dialog>
  );
}
