namespace ITSupportDesk.Api.Domain;

public static class Roles
{
    public const string Admin = "Administrador";
    public const string Technician = "Técnico";

    public static readonly string[] All = { Admin, Technician };
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class Ticket
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Requester { get; set; } = "";
    public string Category { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public string UpdatedBy { get; set; } = "";
    public DateTime? UpdatedAt { get; set; }
}

// Una fila por cada acción sobre un ticket. No tiene relación con Ticket
// a propósito: así el historial sobrevive cuando el ticket se elimina.
public class TicketHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Action { get; set; } = "";
    public string Detail { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
