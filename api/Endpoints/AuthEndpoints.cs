using System.Security.Claims;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        // INICIAR SESIÓN
        group.MapPost("/login", async (
            LoginRequest request,
            HttpContext http,
            AppDbContext db) =>
        {
            var username = (request.Username ?? "").Trim().ToLowerInvariant();
            var ip = http.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
            var throttleKey = $"{ip}|{username}";

            if (LoginThrottle.IsLocked(throttleKey))
            {
                return Results.Json(
                    new { message = "Demasiados intentos fallidos. Espera 5 minutos e inténtalo de nuevo." },
                    statusCode: StatusCodes.Status429TooManyRequests);
            }

            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);

            // Se verifica siempre, aunque el usuario no exista, para que la
            // respuesta tarde lo mismo y no se pueda adivinar qué usuarios existen.
            var passwordIsValid = PasswordHasher.Verify(request.Password ?? "", user?.PasswordHash);

            if (user == null || !passwordIsValid)
            {
                LoginThrottle.RegisterFailure(throttleKey);

                return Results.Json(
                    new { message = "Usuario o contraseña incorrectos." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            LoginThrottle.Reset(throttleKey);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new("DisplayName", user.DisplayName),
                new(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(
                claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await http.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return Results.Ok(new
            {
                username = user.Username,
                displayName = user.DisplayName,
                role = user.Role
            });
        });

        // CERRAR SESIÓN
        group.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        // USUARIO ACTUAL
        group.MapGet("/me", (ClaimsPrincipal user) =>
        {
            return Results.Ok(new
            {
                username = user.Identity!.Name,
                displayName = user.FindFirstValue("DisplayName"),
                role = user.FindFirstValue(ClaimTypes.Role)
            });
        }).RequireAuthorization();
    }
}
