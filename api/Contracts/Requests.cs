using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Contracts;

// CONTRATOS: objetos que describen lo que el cliente envía (o recibe) por HTTP. Se separan de
// las entidades de Domain/ para que el cliente no pueda fijar campos que decide el servidor
// (Id, estado inicial, CreatedBy...). Los validadores de Validation/ revisan estos objetos.

// Datos del formulario de login (lo recibe AuthEndpoints).
public class LoginRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}

// Datos para crear un usuario (lo recibe UserEndpoints y lo revisa UserValidator).
public class CreateUserRequest
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "";
}

// Se usa tanto para crear como para editar un ticket. Nótese que NO incluye el estado:
// cambiarlo tiene su propia ruta (PATCH /status) para registrarlo en el historial.
public class TicketRequest
{
    public string Title { get; set; } = "";
    public string? Description { get; set; } = "";
    public string Requester { get; set; } = "";
    public string Category { get; set; } = "";
    public string Priority { get; set; } = "Media";
}

public class StatusRequest
{
    public string Status { get; set; } = "";
}

// Contadores globales del dashboard (no dependen de filtros ni de la página)
public record TicketStats(int Total, int Pending, int InProgress, int Resolved);

// Respuesta de GET /api/tickets: la página pedida más los datos que el frontend necesita para
// dibujar la paginación (web/src/components/Pagination.tsx) y las tarjetas de estadísticas.
public record TicketPage(
    IReadOnlyList<Ticket> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages,
    TicketStats Stats);
