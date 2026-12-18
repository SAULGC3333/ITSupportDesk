using System.Security.Claims;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Services;

// Registro de cambios de tickets (quién, qué y cuándo). Este código se conecta con
// TicketEndpoints: cada vez que se crea, edita, cambia de estado o elimina un ticket se llama
// aquí. Cualquier endpoint nuevo que modifique tickets debe pasar también por esta clase.
public static class HistoryLog
{
    // Agrega una fila al historial. No guarda por sí sola: el endpoint que la llama hace
    // SaveChanges, así el cambio y su registro se guardan juntos en la misma operación.
    public static void Add(AppDbContext db, int ticketId, ClaimsPrincipal user, string action, string detail)
    {
        db.TicketHistory.Add(new TicketHistory
        {
            TicketId = ticketId,
            Username = user.Identity?.Name ?? "desconocido",
            DisplayName = user.FindFirstValue("DisplayName") ?? "",
            Action = action,
            Detail = detail,
            CreatedAt = DateTime.Now
        });
    }

    // Añade "Campo: «antes» → «después»" solo si el valor cambió
    public static void Track(List<string> changes, string label, string oldValue, string newValue)
    {
        if (oldValue != newValue)
            changes.Add($"{label}: «{Short(oldValue)}» → «{Short(newValue)}»");
    }

    // Recorta textos largos (descripciones) para que el historial siga siendo legible.
    public static string Short(string value) =>
        value.Length <= 60 ? value : value[..60] + "…";
}
