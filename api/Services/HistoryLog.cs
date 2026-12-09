using System.Security.Claims;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Services;

// Registro de cambios de tickets (quién, qué y cuándo)
public static class HistoryLog
{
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

    public static string Short(string value) =>
        value.Length <= 60 ? value : value[..60] + "…";
}
