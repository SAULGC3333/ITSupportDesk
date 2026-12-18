using System.Security.Claims;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Security;
using ITSupportDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Endpoints;

// Gestión de usuarios (/api/users): solo Administrador. Este código se conecta con
// Validation/UserValidator.cs (reglas de datos), Security/PasswordHasher.cs (nunca se guarda
// la contraseña en claro) y con web/src/components/UsersPanel.tsx, que es su pantalla.
public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Por aquí se protege todo el grupo de una vez: cualquier ruta nueva que se agregue
        // dentro de este grupo queda automáticamente restringida a administradores.
        var group = app.MapGroup("/api/users").RequireAuthorization("AdminOnly");

        // LISTAR USUARIOS
        group.MapGet("/", async (AppDbContext db) =>
        {
            var users = await db.Users
                .OrderBy(u => u.Username)
                // Se proyectan solo los campos públicos: el hash de la contraseña jamás sale de la API.
                .Select(u => new { u.Id, u.Username, u.DisplayName, u.Role, u.CreatedAt })
                .ToListAsync();

            return Results.Ok(users);
        });

        // CREAR USUARIO
        group.MapPost("/", async (CreateUserRequest request, AppDbContext db) =>
        {
            var error = UserValidator.Validate(request);

            if (error != null)
                return Results.BadRequest(new { message = error });

            // El nombre de usuario se guarda en minúsculas; AuthEndpoints también lo normaliza
            // al iniciar sesión, así "Admin" y "admin" son la misma cuenta.
            var username = request.Username.Trim().ToLowerInvariant();

            if (await db.Users.AnyAsync(u => u.Username == username))
                return Results.BadRequest(new { message = "Ese nombre de usuario ya existe." });

            var user = new User
            {
                Username = username,
                DisplayName = request.DisplayName.Trim(),
                Role = request.Role.Trim(),
                PasswordHash = PasswordHasher.Hash(request.Password),
                CreatedAt = DateTime.Now
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return Results.Created($"/api/users/{user.Id}", new
            {
                user.Id,
                user.Username,
                user.DisplayName,
                user.Role
            });
        });

        // ELIMINAR USUARIO
        group.MapDelete("/{id:int}", async (
            int id,
            ClaimsPrincipal current,
            AppDbContext db) =>
        {
            var user = await db.Users.FindAsync(id);

            if (user == null)
                return Results.NotFound();

            // Dos protecciones para no dejar el sistema inutilizable: no borrarse a uno mismo
            // y no eliminar al último administrador.
            if (user.Id.ToString() == current.FindFirstValue(ClaimTypes.NameIdentifier))
                return Results.BadRequest(new { message = "No puedes eliminar tu propia cuenta." });

            if (user.Role == Roles.Admin &&
                await db.Users.CountAsync(u => u.Role == Roles.Admin) <= 1)
            {
                return Results.BadRequest(new { message = "Debe existir al menos un administrador." });
            }

            db.Users.Remove(user);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });
    }
}
