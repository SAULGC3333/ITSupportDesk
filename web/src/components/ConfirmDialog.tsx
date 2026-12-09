import { Modal } from "./Modal";

interface ConfirmDialogProps {
  title?: string;
  message: string;
  confirmText?: string;
  onConfirm: () => void;
  onCancel: () => void;
}

export function ConfirmDialog({
  title = "Confirmar",
  message,
  confirmText = "Eliminar",
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  return (
    <Modal title={title} size="small" onClose={onCancel}>
      <p className="modal-message">{message}</p>

      <div className="modal-actions">
        <button type="button" className="secondary-button" onClick={onCancel}>
          Cancelar
        </button>
        <button type="button" className="danger-button" onClick={onConfirm}>
          {confirmText}
        </button>
      </div>
    </Modal>
  );
}
