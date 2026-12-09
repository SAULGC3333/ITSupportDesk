using System.Security.Claims;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Services;
using ITSupportDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Endpoints;

// Tickets: requieren sesión. Eliminar exige rol Administrador.
public static class TicketEndpoints
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;

    public static void MapTicketEndpoints(this IEndpointRouteBuilder app)
    {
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
            var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);

            var query = db.Tickets.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(t => t.Status == status);

            if (!string.IsNullOrWhiteSpace(priority))
                query = query.Where(t => t.Priority == priority);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                var pattern = $"%{EscapeLike(term)}%";
                var idMatch = int.TryParse(term.TrimStart('#'), out var parsedId) ? parsedId : -1;

                query = query.Where(t =>
                    EF.Functions.Like(t.Title, pattern, "\\") ||
                    EF.Functions.Like(t.Requester, pattern, "\\") ||
                    t.Id == idMatch);
            }

            var total = await query.CountAsync();
            var totalPages = Math.Max((int)Math.Ceiling(total / (double)size), 1);
            var current = Math.Clamp(page ?? 1, 1, totalPages);

            var items = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip((current - 1) * size)
                .Take(size)
                .ToListAsync();

            // Contadores globales para el dashboard (sin filtros)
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

    // Evita que %, _ o \ escritos por el usuario actúen como comodines en LIKE
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
