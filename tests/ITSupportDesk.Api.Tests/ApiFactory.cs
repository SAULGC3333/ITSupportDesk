using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace ITSupportDesk.Api.Tests;

// Arranca la API real con una base SQLite temporal propia.
// Cada clase de pruebas usa su propia instancia (IClassFixture), así que no comparten datos.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Contrasena-De-Prueba-1";
    public const string AdminUser = "testadmin";
    public const string TechUser = "testtech";

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"itsupportdesk-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseEnvironment("Testing");
    }

    // Usuarios con contraseña conocida (el arranque normal genera contraseñas aleatorias)
    public virtual async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Users.Add(NewUser(AdminUser, "Admin de prueba", Roles.Admin));
        db.Users.Add(NewUser(TechUser, "Técnico de prueba", Roles.Technician));
        await db.SaveChangesAsync();
    }

    private static User NewUser(string username, string displayName, string role) => new()
    {
        Username = username,
        DisplayName = displayName,
        Role = role,
        PasswordHash = PasswordHasher.Hash(Password),
        CreatedAt = DateTime.Now
    };

    // Cliente con la sesión iniciada (la cookie se guarda sola en el HttpClient)
    public async Task<HttpClient> LoginAsync(string username, string password = Password)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = username, Password = password });
        response.EnsureSuccessStatusCode();

        return client;
    }

    public Task<HttpClient> AdminAsync() => LoginAsync(AdminUser);
    public Task<HttpClient> TechAsync() => LoginAsync(TechUser);

    public static TicketRequest NewTicket(string title = "Asunto de prueba") => new()
    {
        Title = title,
        Requester = "Solicitante",
        Category = "Hardware",
        Priority = "Media",
        Description = "Descripción"
    };

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();

        // SQLite mantiene los archivos abiertos en un pool; hay que liberarlos antes de borrar
        SqliteConnection.ClearAllPools();

        foreach (var file in new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" })
        {
            try { File.Delete(file); } catch (IOException) { /* se limpia en el próximo reinicio del sistema */ }
        }
    }
}
