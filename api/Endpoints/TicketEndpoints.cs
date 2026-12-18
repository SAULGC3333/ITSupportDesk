using System.Security.Claims;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Services;
using ITSupportDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Endpoints;

// Endpoints de tickets (/api/tickets). Todo el grupo exige sesión; eliminar además exige rol
// Administrador. Este código se conecta con: TicketValidator (validar datos), HistoryLog
// (auditoría de cada cambio) y, en el frontend, con web/src/pages/Dashboard.tsx, que
// consume esta lista paginada a través de web/src/api/client.ts.
public static class TicketEndpoints
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;

    public static void MapTicketEndpoints(this IEndpointRouteBuilder app)
    {
        // Por aquí pasa todo: RequireAuthorization() en el grupo protege TODAS las rutas de abajo.
        var group = app.MapGroup("/api/tickets").RequireAuthorization();

        // CONSULTAR TICKETS (paginado y filtrado en el servidor)
        group.MapGet("/", async (
            AppDbContext db,
            int? page,
            int? pageSize,
            string? search,
            string? status,
            string? priority) =>
        {
            // Este pedazo de código evita que alguien pida pageSize=1000000: se limita de 1 a 50.
            var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);

            var query = db.Tickets.AsNoTracking().AsQueryable();

            // Los filtros se acumulan sobre la misma consulta; EF Core los traduce a un único
            // SQL con WHERE, así que la base de datos filtra y no la memoria del servidor.
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(t => t.Status == status);

            if (!string.IsNullOrWhiteSpace(priority))
                query = query.Where(t => t.Priority == priority);

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Búsqueda: por asunto o solicitante (LIKE) o por número exacto de ticket (#12 o 12).
                var term = search.Trim();
                var pattern = $"%{EscapeLike(term)}%";
                var idMatch = int.TryParse(term.TrimStart('#'), out var parsedId) ? parsedId : -1;

                query = query.Where(t =>
                    EF.Functions.Like(t.Title, pattern, "\\") ||
                    EF.Functions.Like(t.Requester, pattern, "\\") ||
                    t.Id == idMatch);
            }

            // Paginación: primero se cuenta el total filtrado, y con eso se corrige la página
            // pedida (si piden la 99 pero solo hay 3, se devuelve la 3). El frontend (Dashboard.tsx)
            // vuelve a ajustar su página con el valor que devuelve el servidor.
            var total = await query.CountAsync();
            var totalPages = Math.Max((int)Math.Ceiling(total / (double)size), 1);
            var current = Math.Clamp(page ?? 1, 1, totalPages);

            var items = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip((current - 1) * size)
                .Take(size)
                .ToListAsync();

            // También se calculan los contadores de las tarjetas del dashboard. Se hacen sobre
            // db.Tickets (no sobre `query`) a propósito: ignoran los filtros y la búsqueda.
            var counts = await db.Tickets
                .GroupBy(t => t.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            int Count(string s) => counts.GetValueOrDefault(s);

            var stats = new TicketStats(
                counts.Values.Sum(),
                Count("Pendiente"),
                Count("En proceso"),
                Count("Resuelto"));

            return Results.Ok(new TicketPage(items, total, current, size, totalPages, stats));
        });

        // CREAR TICKET
        group.MapPost("/", async (
            TicketRequest request,
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            var error = TicketValidator.Validate(request);

            if (error != null)
                return Results.BadRequest(new { message = error });

            // Este código convierte la petición validada en la entidad Ticket (Domain/Models.cs).
            // El estado inicial lo decide el servidor y no el cliente.
            var ticket = new Ticket
            {
                Title = request.Title.Trim(),
                Description = (request.Description ?? "").Trim(),
                Requester = request.Requester.Trim(),
                Category = request.Category.Trim(),
                Priority = request.Priority.Trim(),
                Status = TicketValidator.DefaultStatus,
                CreatedAt = DateTime.Now,
                CreatedBy = user.Identity?.Name ?? "",
                UpdatedBy = user.Identity?.Name ?? "",
                UpdatedAt = DateTime.Now
            };

            db.Tickets.Add(ticket);
            await db.SaveChangesAsync(); // necesario para obtener el Id

            // Se registra en el historial DESPUÉS de guardar, porque el historial necesita el Id.

            HistoryLog.Add(db, ticket.Id, user, "Creó", $"Ticket «{HistoryLog.Short(ticket.Title)}»");
            await db.SaveChangesAsync();

            return Results.Created($"/api/tickets/{ticket.Id}", ticket);
        });

        // EDITAR TICKET
        group.MapPut("/{id:int}", async (
            int id,
            TicketRequest request,
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            var ticket = await db.Tickets.FindAsync(id);

            if (ticket == null)
                return Results.NotFound();

            var error = TicketValidator.Validate(request);

            if (error != null)
                return Results.BadRequest(new { message = error });

            // Track compara valor anterior contra nuevo y solo agrega a la lista lo que cambió.
            // Si la lista queda vacía (edición sin cambios reales) no se escribe nada en el historial.
            var changes = new List<string>();
            HistoryLog.Track(changes, "Solicitante", ticket.Requester, request.Requester.Trim());
            HistoryLog.Track(changes, "Asunto", ticket.Title, request.Title.Trim());
            HistoryLog.Track(changes, "Categoría", ticket.Category, request.Category.Trim());
            HistoryLog.Track(changes, "Prioridad", ticket.Priority, request.Priority.Trim());
            HistoryLog.Track(changes, "Descripción", ticket.Description, (request.Description ?? "").Trim());

            ticket.Title = request.Title.Trim();
            ticket.Description = (request.Description ?? "").Trim();
            ticket.Requester = request.Requester.Trim();
            ticket.Category = request.Category.Trim();
            ticket.Priority = request.Priority.Trim();

            if (changes.Count > 0)
            {
                ticket.UpdatedBy = user.Identity?.Name ?? "";
                ticket.UpdatedAt = DateTime.Now;
                HistoryLog.Add(db, ticket.Id, user, "Editó", string.Join("; ", changes));
            }

            await db.SaveChangesAsync();

            return Results.Ok(ticket);
        });

        // CAMBIAR ESTADO
        group.MapPatch("/{id:int}/status", async (
            int id,
            StatusRequest request,
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            var ticket = await db.Tickets.FindAsync(id);

            if (ticket == null)
                return Results.NotFound();

            if (request == null || !TicketValidator.Statuses.Contains(request.Status))
                return Results.BadRequest(new { message = "Estado no válido." });

            // Solo se registra y se actualiza si el estado realmente cambió.
            if (ticket.Status != request.Status)
            {
                HistoryLog.Add(db, ticket.Id, user, "Cambió estado",
                    $"{ticket.Status} → {request.Status}");

                ticket.Status = request.Status;
                ticket.UpdatedBy = user.Identity?.Name ?? "";
                ticket.UpdatedAt = DateTime.Now;
            }

            await db.SaveChangesAsync();

            return Results.Ok(ticket);
        });

        // HISTORIAL DE UN TICKET (también de tickets ya eliminados)
        // Consulta TicketHistory directamente por TicketId, sin pasar por la tabla Tickets.
        // Por eso funciona aunque el ticket ya no exista. Lo muestra HistoryDialog.tsx.
        group.MapGet("/{id:int}/history", async (int id, AppDbContext db) =>
        {
            var history = await db.TicketHistory
                .Where(h => h.TicketId == id)
                .OrderByDescending(h => h.CreatedAt)
                .ThenByDescending(h => h.Id)
                .ToListAsync();

            return Results.Ok(history);
        });

        // ELIMINAR TICKET (solo Administrador)
        // La política se aplica al final de esta ruta (ver .RequireAuthorization("AdminOnly")).
        // Aunque un Técnico mande la petición a mano, el servidor responde 403: ocultar el botón
        // en la interfaz es solo comodidad, la seguridad real está aquí.
        group.MapDelete("/{id:int}", async (
            int id,
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            var ticket = await db.Tickets.FindAsync(id);

            if (ticket == null)
                return Results.NotFound();

            // El historial se conserva aunque el ticket se elimine
            HistoryLog.Add(db, ticket.Id, user, "Eliminó", $"Ticket «{HistoryLog.Short(ticket.Title)}»");

            db.Tickets.Remove(ticket);

            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");
    }

    // Este pedazo de código se usa en la búsqueda de arriba. Evita que %, _ o \ escritos por el usuario actúen como comodines en LIKE
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
