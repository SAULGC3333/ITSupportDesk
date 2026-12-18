using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Validation;

namespace ITSupportDesk.Api.Endpoints;

// Valores permitidos, para que la interfaz no tenga que duplicar estas listas.
// Este código se conecta con TicketValidator/Roles (la única fuente de verdad) y con
// web/src/context/Meta.tsx, que lo descarga una vez al iniciar sesión y alimenta los
// desplegables del formulario. Si se agrega una categoría nueva, solo se cambia en el API.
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
