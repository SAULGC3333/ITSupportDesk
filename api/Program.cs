using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

// PROGRAM.CS: punto de entrada de la API.
// Este archivo solo "arma" la aplicación: registra servicios (base de datos, login,
// permisos), configura el orden del pipeline HTTP y delega cada área a su propia clase
// dentro de la carpeta Endpoints/. La lógica de negocio NO vive aquí.

var builder = WebApplication.CreateBuilder(args);

// Este pedazo de código registra la base de datos. AppDbContext (carpeta Data/) es la
// clase que usan todos los endpoints para leer y guardar. SQLite (la ruta se puede cambiar con ConnectionStrings__Default)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Default") ?? "Data Source=itsupportdesk.db"));

// Por aquí se configura el login. Cuando AuthEndpoints valida usuario y contraseña,
// llama a SignInAsync y ESTE código es el que define cómo es la cookie resultante.
// Autenticación con cookie (el navegador la guarda y JavaScript no puede leerla)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "itsupport.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // Es una API: en lugar de redirigir, responde con el código HTTP
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Define la política "AdminOnly". Este código se conecta con TicketEndpoints (eliminar
// tickets) y UserEndpoints (todo el grupo /api/users), que la piden con RequireAuthorization.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Admin));
});

var app = builder.Build();

// Antes de aceptar peticiones: aplica migraciones y crea los usuarios iniciales
// (ver Data/DbInitializer.cs).
await DbInitializer.InitializeAsync(app.Services, app.Configuration);

// El ORDEN importa: primero los archivos estáticos (la interfaz React compilada en
// wwwroot, generada por `npm run build` en web/), después autenticación y autorización,
// y al final los endpoints. Por eso la página de login es pública pero /api/* no.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// Cada línea conecta una clase de la carpeta Endpoints/ con su ruta base.
app.MapAuthEndpoints();
app.MapMetaEndpoints();
app.MapUserEndpoints();
app.MapTicketEndpoints();

app.Run();

// Necesario para que el proyecto de pruebas pueda arrancar la API (WebApplicationFactory)
public partial class Program;
