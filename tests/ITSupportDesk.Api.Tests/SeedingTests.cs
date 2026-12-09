using System.Net;
using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Data;
using Microsoft.AspNetCore.Hosting;

namespace ITSupportDesk.Api.Tests;

// Arranque con el modo demo activado: contraseñas fijas y tickets de ejemplo
public class DemoModeFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Seed:DemoAccounts", "true");
        builder.UseSetting("Seed:DemoTickets", "true");
    }
}

// Arranque con contraseñas definidas por configuración
public class ConfiguredPasswordsFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Seed:AdminPassword", "Clave-Configurada-Admin-1");
    }
}

public class DemoModeTests : IClassFixture<DemoModeFactory>
{
    private readonly DemoModeFactory _factory;

    public DemoModeTests(DemoModeFactory factory) => _factory = factory;

    private static LoginRequest Login(string user, string password) =>
        new() { Username = user, Password = password };

    [Fact]
    public async Task DemoMode_CreatesAdminAndTechnicianWithPublicPasswords()
    {
        var client = _factory.CreateClient();

        var admin = await client.PostAsJsonAsync("/api/auth/login", Login("admin", DemoCredentials.AdminPassword));
        var tech = await client.PostAsJsonAsync("/api/auth/login", Login("tecnico", DemoCredentials.TechnicianPassword));

        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tech.StatusCode);
        Assert.Contains("Administrador", await admin.Content.ReadAsStringAsync());
        Assert.Contains("Técnico", await tech.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DemoMode_LoadsSampleTickets()
    {
        var client = await _factory.LoginAsync("admin", DemoCredentials.AdminPassword);

        var page = await client.GetFromJsonAsync<TicketPage>("/api/tickets");

        Assert.Equal(12, page!.Total);
    }
}

public class DefaultSeedingTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public DefaultSeedingTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ByDefault_PublicDemoPasswordsDoNotWork()
    {
        // Sin activar el modo demo, las contraseñas públicas del repositorio no deben abrir ninguna cuenta.
        var client = _factory.CreateClient();

        var admin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "admin", Password = DemoCredentials.AdminPassword });
        var tech = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "tecnico", Password = DemoCredentials.TechnicianPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, admin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, tech.StatusCode);
    }

    [Fact]
    public async Task ByDefault_NoSampleTicketsAreLoaded()
    {
        var client = await _factory.AdminAsync();

        var page = await client.GetFromJsonAsync<TicketPage>("/api/tickets");

        Assert.Equal(0, page!.Total);
    }
}

public class ConfiguredPasswordTests : IClassFixture<ConfiguredPasswordsFactory>
{
    private readonly ConfiguredPasswordsFactory _factory;

    public ConfiguredPasswordTests(ConfiguredPasswordsFactory factory) => _factory = factory;

    [Fact]
    public async Task ConfiguredAdminPassword_IsUsedInsteadOfARandomOne()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "admin", Password = "Clave-Configurada-Admin-1" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
