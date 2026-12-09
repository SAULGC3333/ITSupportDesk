import "@testing-library/jest-dom/vitest";

// jsdom no implementa los métodos de <dialog>; esta versión mínima basta para las pruebas
if (typeof HTMLDialogElement !== "undefined") {
  HTMLDialogElement.prototype.showModal = function showModal() {
    this.setAttribute("open", "");
  };

  HTMLDialogElement.prototype.close = function close() {
    this.removeAttribute("open");
    this.dispatchEvent(new Event("close"));
  };
}
