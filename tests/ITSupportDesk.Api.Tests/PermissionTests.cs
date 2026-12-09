using System.Net;
using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Tests;

public class PermissionTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public PermissionTests(ApiFactory factory) => _factory = factory;

    private static CreateUserRequest NewUser(string username, string role = Roles.Technician) => new()
    {
        Username = username,
        DisplayName = "Usuario de prueba",
        Password = "12345678",
        Role = role
    };

    private static async Task<int> CreateTicketAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Ticket>())!.Id;
    }

    [Fact]
    public async Task Technician_CannotDeleteTickets()
    {
        var tech = await _factory.TechAsync();
        var id = await CreateTicketAsync(tech);

        var response = await tech.DeleteAsync($"/api/tickets/{id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDeleteTickets()
    {
        var admin = await _factory.AdminAsync();
        var id = await CreateTicketAsync(admin);

        var response = await admin.DeleteAsync($"/api/tickets/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/tickets/{id}")).StatusCode);
    }

    [Fact]
    public async Task Technician_CannotListOrCreateUsers()
    {
        var tech = await _factory.TechAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await tech.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await tech.PostAsJsonAsync("/api/users", NewUser("intruso"))).StatusCode);
    }

    [Fact]
    public async Task Technician_CanCreateEditAndChangeStatusOfTickets()
    {
        var tech = await _factory.TechAsync();
        var id = await CreateTicketAsync(tech);

        var edit = await tech.PutAsJsonAsync($"/api/tickets/{id}", ApiFactory.NewTicket("Editado"));
        var status = await tech.PatchAsJsonAsync($"/api/tickets/{id}/status", new StatusRequest { Status = "Resuelto" });

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateAndDeleteUsers()
    {
        var admin = await _factory.AdminAsync();

        var created = await admin.PostAsJsonAsync("/api/users", NewUser("nuevo.usuario"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        // El usuario nuevo puede iniciar sesión
        var login = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "nuevo.usuario", Password = "12345678" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var users = await admin.GetFromJsonAsync<List<UserDto>>("/api/users");
        var id = users!.Single(u => u.Username == "nuevo.usuario").Id;

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/users/{id}")).StatusCode);
    }

    [Fact]
    public async Task CreateUser_RejectsDuplicatesAndInvalidData()
    {
        var admin = await _factory.AdminAsync();

        Assert.Equal(HttpStatusCode.Created,
            (await admin.PostAsJsonAsync("/api/users", NewUser("duplicado"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/users", NewUser("DUPLICADO"))).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/users", NewUser("ab"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/users", NewUser("con espacios"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/users", NewUser("rol.malo", "SuperAdmin"))).StatusCode);

        var shortPassword = NewUser("clave.corta");
        shortPassword.Password = "123";
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/users", shortPassword)).StatusCode);
    }

    [Fact]
    public async Task Admin_CannotDeleteOwnAccount()
    {
        var admin = await _factory.AdminAsync();
        var users = await admin.GetFromJsonAsync<List<UserDto>>("/api/users");
        var ownId = users!.Single(u => u.Username == ApiFactory.AdminUser).Id;

        var response = await admin.DeleteAsync($"/api/users/{ownId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UserList_NeverExposesPasswordHashes()
    {
        var admin = await _factory.AdminAsync();

        var json = await admin.GetStringAsync("/api/users");

        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("v1.", json);
    }

    private record UserDto(int Id, string Username, string DisplayName, string Role);
}
