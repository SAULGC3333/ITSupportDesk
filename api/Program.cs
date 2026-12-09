using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// SQLite (la ruta se puede cambiar con ConnectionStrings__Default)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Default") ?? "Data Source=itsupportdesk.db"));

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

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Admin));
});

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services, app.Configuration);

// Sirve la interfaz React compilada (carpeta wwwroot) cuando existe
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapMetaEndpoints();
app.MapUserEndpoints();
app.MapTicketEndpoints();

app.Run();

// Necesario para que el proyecto de pruebas pueda arrancar la API (WebApplicationFactory)
public partial class Program;
