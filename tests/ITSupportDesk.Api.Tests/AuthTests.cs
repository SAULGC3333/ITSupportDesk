using System.Net;
using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;

namespace ITSupportDesk.Api.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsUserAndRole()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = ApiFactory.AdminUser, Password = ApiFactory.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("Administrador", body!["role"]);
    }

    [Fact]
    public async Task Login_IsCaseInsensitiveForUsername()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "  TESTADMIN ", Password = ApiFactory.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = ApiFactory.AdminUser, Password = "incorrecta" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownUser_GivesSameErrorAsWrongPassword()
    {
        var client = _factory.CreateClient();

        var unknown = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "no-existe", Password = "loquesea" });
        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = ApiFactory.TechUser, Password = "loquesea" });

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(
            await wrongPassword.Content.ReadAsStringAsync(),
            await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_IsLockedAfterFiveFailures()
    {
        var client = _factory.CreateClient();
        var request = new LoginRequest { Username = "bloqueado", Password = "mal" };

        for (var i = 0; i < 5; i++)
        {
            var failed = await client.PostAsJsonAsync("/api/auth/login", request);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var locked = await client.PostAsJsonAsync("/api/auth/login", request);

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoints_WithoutSession_Return401()
    {
        var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Meta_PublishesAllowedValuesToLoggedUsersOnly()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/meta")).StatusCode);

        var tech = await _factory.TechAsync();
        var meta = await tech.GetFromJsonAsync<Dictionary<string, string[]>>("/api/meta");

        Assert.Contains("Hardware", meta!["categories"]);
        Assert.Equal(new[] { "Pendiente", "En proceso", "Resuelto" }, meta["statuses"]);
        Assert.Equal(new[] { "Administrador", "Técnico" }, meta["roles"]);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        var client = await _factory.TechAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}
