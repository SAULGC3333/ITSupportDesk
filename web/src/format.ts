// Funciones pequeñas de formato que comparten varios componentes (tablas, historial, usuarios).

// Muestra fechas en formato corto y local; devuelve "—" si no hay fecha.
export function formatDate(value: string | null | undefined): string {
  if (!value) return "—";

  return new Date(value).toLocaleString("es", {
    dateStyle: "short",
    timeStyle: "short",
  });
}

// "En proceso" -> "en-proceso" (para nombres de clases CSS)
export function slug(value: string): string {
  return value
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase()
    .replace(/\s+/g, "-");
}

// Convierte cualquier error capturado (catch) en un texto seguro para mostrar al usuario.
export function errorText(error: unknown): string {
  return error instanceof Error ? error.message : "Ocurrió un error inesperado.";
}
