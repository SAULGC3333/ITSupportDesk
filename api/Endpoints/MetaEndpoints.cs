using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Validation;

namespace ITSupportDesk.Api.Endpoints;

// Valores permitidos, para que la interfaz no tenga que duplicar estas listas
public static class MetaEndpoints
{
    public static void MapMetaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/meta", () => Results.Ok(new
        {
            categories = TicketValidator.Categories,
            priorities = TicketValidator.Priorities,
            statuses = TicketValidator.Statuses,
            roles = Roles.All
        })).RequireAuthorization();
    }
}
