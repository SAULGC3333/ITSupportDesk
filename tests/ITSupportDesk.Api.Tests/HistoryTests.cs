using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Tests;

public class HistoryTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public HistoryTests(ApiFactory factory) => _factory = factory;

    private static async Task<List<TicketHistory>> GetHistoryAsync(HttpClient client, int id) =>
        (await client.GetFromJsonAsync<List<TicketHistory>>($"/api/tickets/{id}/history"))!;

    [Fact]
    public async Task EveryChange_IsRecordedWithWhoAndWhat_NewestFirst()
    {
        var tech = await _factory.TechAsync();

        var ticket = await (await tech.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket("Original")))
            .Content.ReadFromJsonAsync<Ticket>();

        var edit = ApiFactory.NewTicket("Cambiado");
        edit.Priority = "Urgente";
        await tech.PutAsJsonAsync($"/api/tickets/{ticket!.Id}", edit);
        await tech.PatchAsJsonAsync($"/api/tickets/{ticket.Id}/status", new StatusRequest { Status = "En proceso" });

        var history = await GetHistoryAsync(tech, ticket.Id);

        Assert.Equal(new[] { "Cambió estado", "Editó", "Creó" }, history.Select(h => h.Action));
        Assert.All(history, h => Assert.Equal(ApiFactory.TechUser, h.Username));
        Assert.Contains("Pendiente → En proceso", history[0].Detail);
        Assert.Contains("«Original» → «Cambiado»", history[1].Detail);
        Assert.Contains("«Media» → «Urgente»", history[1].Detail);
    }

    [Fact]
    public async Task Edit_WithoutRealChanges_DoesNotAddHistory()
    {
        var tech = await _factory.TechAsync();
        var request = ApiFactory.NewTicket();
        var ticket = await (await tech.PostAsJsonAsync("/api/tickets", request))
            .Content.ReadFromJsonAsync<Ticket>();

        await tech.PutAsJsonAsync($"/api/tickets/{ticket!.Id}", request);
        await tech.PatchAsJsonAsync($"/api/tickets/{ticket.Id}/status", new StatusRequest { Status = "Pendiente" });

        var history = await GetHistoryAsync(tech, ticket.Id);

        Assert.Single(history);
    }

    [Fact]
    public async Task UpdatedBy_ReflectsWhoLastModifiedTheTicket()
    {
        var tech = await _factory.TechAsync();
        var admin = await _factory.AdminAsync();

        var ticket = await (await tech.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket()))
            .Content.ReadFromJsonAsync<Ticket>();

        var updated = await (await admin.PatchAsJsonAsync($"/api/tickets/{ticket!.Id}/status",
                new StatusRequest { Status = "Resuelto" }))
            .Content.ReadFromJsonAsync<Ticket>();

        Assert.Equal(ApiFactory.TechUser, updated!.CreatedBy);
        Assert.Equal(ApiFactory.AdminUser, updated.UpdatedBy);
    }

    [Fact]
    public async Task History_SurvivesTicketDeletion()
    {
        var admin = await _factory.AdminAsync();
        var ticket = await (await admin.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket("Se borrará")))
            .Content.ReadFromJsonAsync<Ticket>();

        await admin.DeleteAsync($"/api/tickets/{ticket!.Id}");

        var history = await GetHistoryAsync(admin, ticket.Id);

        Assert.Equal(new[] { "Eliminó", "Creó" }, history.Select(h => h.Action));
    }
}
