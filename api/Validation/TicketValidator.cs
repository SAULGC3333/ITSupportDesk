using ITSupportDesk.Api.Contracts;

namespace ITSupportDesk.Api.Validation;

// Devuelve null si todo está bien, o el mensaje de error si algo falla.
public static class TicketValidator
{
    public const string DefaultStatus = "Pendiente";

    public static readonly string[] Categories =
        { "Hardware", "Software", "Red e Internet", "Impresoras", "Otros" };

    public static readonly string[] Priorities =
        { "Baja", "Media", "Alta", "Urgente" };

    public static readonly string[] Statuses =
        { "Pendiente", "En proceso", "Resuelto" };

    public static string? Validate(TicketRequest? request)
    {
        if (request == null)
            return "La solicitud está vacía.";

        if (string.IsNullOrWhiteSpace(request.Requester))
            return "El nombre del solicitante es obligatorio.";

        if (request.Requester.Trim().Length > 100)
            return "El nombre del solicitante no puede pasar de 100 caracteres.";

        if (string.IsNullOrWhiteSpace(request.Title))
            return "El asunto es obligatorio.";

        if (request.Title.Trim().Length > 100)
            return "El asunto no puede pasar de 100 caracteres.";

        if ((request.Description?.Trim().Length ?? 0) > 500)
            return "La descripción no puede pasar de 500 caracteres.";

        if (!Categories.Contains(request.Category?.Trim()))
            return "Categoría no válida.";

        if (!Priorities.Contains(request.Priority?.Trim()))
            return "Prioridad no válida.";

        return null;
    }
}
