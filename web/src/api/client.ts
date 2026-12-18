import type {
  CurrentUser,
  HistoryEntry,
  Meta,
  NewUserInput,
  Ticket,
  TicketInput,
  TicketPage,
  TicketQuery,
  UserRow,
} from "../types";

// API/CLIENT.TS: la ÚNICA capa del frontend que habla con el servidor. Ningún componente usa
// fetch directamente; todos llaman a funciones de `api` (al final del archivo). Así los errores,
// la sesión expirada y los tipos se manejan en un solo lugar. Este código se conecta con los
// endpoints de la carpeta api/Endpoints/ (cada función de abajo corresponde a una ruta).

// Error con el código HTTP incluido, para que los componentes puedan mostrar el mensaje del servidor.
export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

// App registra aquí qué hacer cuando la sesión expira (mostrar el login)
// (App.tsx lo configura al arrancar). Por aquí se entera el frontend de que la cookie venció.
let onUnauthorized: () => void = () => {};

export function setUnauthorizedHandler(handler: () => void) {
  onUnauthorized = handler;
}

// Saca el texto de error de la respuesta del servidor (los endpoints devuelven { message }).
// También traduce el 403 a un mensaje claro para un Técnico que intente una acción de administrador.
async function errorMessage(response: Response, fallback: string): Promise<string> {
  if (response.status === 403) return "No tienes permisos para esta acción.";

  try {
    const data = await response.json();
    if (data && typeof data.message === "string") return data.message;
  } catch {
    // La respuesta no traía JSON: se usa el mensaje por defecto
  }

  return fallback;
}

// Este pedazo de código es el centro de todo: hace el fetch, detecta sesión expirada,
// convierte errores HTTP en ApiError y devuelve el JSON ya tipado.
async function request<T>(
  path: string,
  init: RequestInit = {},
  fallback = "No se pudo completar la operación.",
): Promise<T> {
  const response = await fetch(path, init);

  // 401 en cualquier llamada (menos el login) = la sesión expiró
  if (response.status === 401 && path !== "/api/auth/login") {
    onUnauthorized();
    throw new ApiError("Tu sesión expiró. Inicia sesión de nuevo.", 401);
  }

  if (!response.ok) {
    throw new ApiError(await errorMessage(response, fallback), response.status);
  }

  if (response.status === 204) return undefined as T;

  return (await response.json()) as T;
}

// Atajo para armar peticiones con cuerpo JSON.
function json(method: string, body?: unknown): RequestInit {
  return {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  };
}

// Convierte los filtros de pantalla en parámetros de URL para GET /api/tickets.
// Solo se envían los filtros que tienen valor. Se exporta para poder probarla (client.test.ts).
export function ticketQueryString(query: TicketQuery): string {
  const params = new URLSearchParams({
    page: String(query.page),
    pageSize: String(query.pageSize),
  });

  if (query.search.trim()) params.set("search", query.search.trim());
  if (query.status) params.set("status", query.status);
  if (query.priority) params.set("priority", query.priority);

  return params.toString();
}

// Objeto que usan los componentes: api.listTickets(...), api.login(...), etc.
export const api = {
  // Sesión
  login: (username: string, password: string) =>
    request<CurrentUser>("/api/auth/login", json("POST", { username, password }), "No se pudo iniciar sesión."),
  logout: () => request<void>("/api/auth/logout", json("POST")),
  me: () => request<CurrentUser>("/api/auth/me"),
  meta: () => request<Meta>("/api/meta"),

  // Tickets
  listTickets: (query: TicketQuery) =>
    request<TicketPage>(`/api/tickets?${ticketQueryString(query)}`, {}, "No se pudieron cargar los tickets."),
  createTicket: (input: TicketInput) =>
    request<Ticket>("/api/tickets", json("POST", input), "No se pudo registrar el ticket."),
  updateTicket: (id: number, input: TicketInput) =>
    request<Ticket>(`/api/tickets/${id}`, json("PUT", input), "No se pudo editar el ticket."),
  updateStatus: (id: number, status: string) =>
    request<Ticket>(`/api/tickets/${id}/status`, json("PATCH", { status }), "No se pudo actualizar el estado."),
  deleteTicket: (id: number) =>
    request<void>(`/api/tickets/${id}`, json("DELETE"), "No se pudo eliminar el ticket."),
  history: (id: number) =>
    request<HistoryEntry[]>(`/api/tickets/${id}/history`, {}, "No se pudo cargar el historial."),

  // Usuarios (Administrador)
  listUsers: () => request<UserRow[]>("/api/users", {}, "No se pudieron cargar los usuarios."),
  createUser: (input: NewUserInput) =>
    request<UserRow>("/api/users", json("POST", input), "No se pudo crear el usuario."),
  deleteUser: (id: number) =>
    request<void>(`/api/users/${id}`, json("DELETE"), "No se pudo eliminar el usuario."),
};
