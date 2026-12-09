export type Role = "Administrador" | "Técnico";

export interface CurrentUser {
  username: string;
  displayName: string;
  role: Role;
}

export interface Ticket {
  id: number;
  title: string;
  description: string;
  requester: string;
  category: string;
  priority: string;
  status: string;
  createdAt: string;
  createdBy: string;
  updatedBy: string;
  updatedAt: string | null;
}

export interface TicketInput {
  title: string;
  requester: string;
  category: string;
  priority: string;
  description: string;
}

export interface TicketStats {
  total: number;
  pending: number;
  inProgress: number;
  resolved: number;
}

export interface TicketPage {
  items: Ticket[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
  stats: TicketStats;
}

export interface TicketQuery {
  page: number;
  pageSize: number;
  search: string;
  status: string;
  priority: string;
}

export interface HistoryEntry {
  id: number;
  ticketId: number;
  username: string;
  displayName: string;
  action: string;
  detail: string;
  createdAt: string;
}

export interface UserRow {
  id: number;
  username: string;
  displayName: string;
  role: Role;
  createdAt: string;
}

export interface NewUserInput {
  username: string;
  displayName: string;
  password: string;
  role: string;
}

// Valores permitidos que publica el servidor (GET /api/meta)
export interface Meta {
  categories: string[];
  priorities: string[];
  statuses: string[];
  roles: string[];
}
