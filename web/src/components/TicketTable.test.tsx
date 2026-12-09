import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { MetaProvider } from "../context/Meta";
import type { Meta, Ticket } from "../types";
import { TicketTable } from "./TicketTable";

const meta: Meta = {
  categories: ["Hardware", "Software"],
  priorities: ["Baja", "Media", "Alta", "Urgente"],
  statuses: ["Pendiente", "En proceso", "Resuelto"],
  roles: ["Administrador", "Técnico"],
};

const ticket: Ticket = {
  id: 7,
  title: "Impresora sin conexión",
  description: "",
  requester: "Laura",
  category: "Hardware",
  priority: "Urgente",
  status: "Pendiente",
  createdAt: "2026-12-01T10:00:00",
  createdBy: "tecnico",
  updatedBy: "admin",
  updatedAt: "2026-12-02T11:30:00",
};

function renderTable(isAdmin: boolean, tickets: Ticket[] = [ticket]) {
  const handlers = {
    onStatusChange: vi.fn(),
    onEdit: vi.fn(),
    onHistory: vi.fn(),
    onDelete: vi.fn(),
  };

  render(
    <MetaProvider meta={meta}>
      <TicketTable tickets={tickets} isAdmin={isAdmin} {...handlers} />
    </MetaProvider>,
  );

  return handlers;
}

describe("TicketTable", () => {
  it("muestra el botón Eliminar solo al Administrador", () => {
    const { unmount } = render(
      <MetaProvider meta={meta}>
        <TicketTable tickets={[ticket]} isAdmin={false} onStatusChange={vi.fn()} onEdit={vi.fn()} onHistory={vi.fn()} onDelete={vi.fn()} />
      </MetaProvider>,
    );
    expect(screen.queryByRole("button", { name: "Eliminar" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Editar" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Historial" })).toBeInTheDocument();
    unmount();

    renderTable(true);
    expect(screen.getByRole("button", { name: "Eliminar" })).toBeInTheDocument();
  });

  it("muestra la última modificación (quién) y la prioridad", () => {
    renderTable(false);

    expect(screen.getByText("admin")).toBeInTheDocument();
    expect(screen.getByText("Urgente")).toHaveClass("badge-urgente");
  });

  it("muestra el HTML de un ticket como texto, sin interpretarlo", () => {
    const malicious = { ...ticket, title: '<img src=x onerror="alert(1)">', requester: "<b>negrita</b>" };
    const { container } = render(
      <MetaProvider meta={meta}>
        <TicketTable tickets={[malicious]} isAdmin={false} onStatusChange={vi.fn()} onEdit={vi.fn()} onHistory={vi.fn()} onDelete={vi.fn()} />
      </MetaProvider>,
    );

    expect(screen.getByText('<img src=x onerror="alert(1)">')).toBeInTheDocument();
    expect(screen.getByText("<b>negrita</b>")).toBeInTheDocument();
    expect(container.querySelector("img")).toBeNull();
    expect(container.querySelector("b")).toBeNull();
  });

  it("avisa al cambiar el estado y al pulsar las acciones", async () => {
    const handlers = renderTable(true);

    await userEvent.selectOptions(screen.getByLabelText("Estado del ticket #7"), "Resuelto");
    await userEvent.click(screen.getByRole("button", { name: "Editar" }));
    await userEvent.click(screen.getByRole("button", { name: "Historial" }));
    await userEvent.click(screen.getByRole("button", { name: "Eliminar" }));

    expect(handlers.onStatusChange).toHaveBeenCalledWith(ticket, "Resuelto");
    expect(handlers.onEdit).toHaveBeenCalledWith(ticket);
    expect(handlers.onHistory).toHaveBeenCalledWith(ticket);
    expect(handlers.onDelete).toHaveBeenCalledWith(ticket);
  });
});
