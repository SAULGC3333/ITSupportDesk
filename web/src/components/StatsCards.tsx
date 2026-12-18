import type { TicketStats } from "../types";

// Las cuatro tarjetas de arriba. Los números salen de `stats` en la respuesta de GET /api/tickets,
// que el servidor calcula sobre TODOS los tickets sin importar los filtros activos.
export function StatsCards({ stats }: { stats: TicketStats | undefined }) {
  const cards = [
    { label: "Total de tickets", value: stats?.total },
    { label: "Pendientes", value: stats?.pending },
    { label: "En proceso", value: stats?.inProgress },
    { label: "Resueltos", value: stats?.resolved },
  ];

  return (
    <section className="stats" aria-label="Resumen de tickets">
      {cards.map((card) => (
        <div className="stat-card" key={card.label}>
          <span>{card.label}</span>
          <h2>{card.value ?? 0}</h2>
        </div>
      ))}
    </section>
  );
}
