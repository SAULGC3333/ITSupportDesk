using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Contracts;

public class LoginRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public class CreateUserRequest
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "";
}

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

public record TicketPage(
    IReadOnlyList<Ticket> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages,
    TicketStats Stats);
