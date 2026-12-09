using System.Net;
using System.Net.Http.Json;
using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Tests;

// Validación de datos (no necesita datos compartidos entre pruebas)
public class TicketValidationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TicketValidationTests(ApiFactory factory) => _factory = factory;

    public static TheoryData<string, Action<TicketRequest>> InvalidTickets => new()
    {
        { "solicitante vacío", t => t.Requester = "   " },
        { "asunto vacío", t => t.Title = "" },
        { "asunto demasiado largo", t => t.Title = new string('a', 101) },
        { "solicitante demasiado largo", t => t.Requester = new string('a', 101) },
        { "descripción demasiado larga", t => t.Description = new string('a', 501) },
        { "categoría inventada", t => t.Category = "Magia" },
        { "prioridad inventada", t => t.Priority = "Crítica" },
    };

    [Theory]
    [MemberData(nameof(InvalidTickets))]
    public async Task CreateTicket_WithInvalidData_Returns400WithMessage(string _, Action<TicketRequest> break_)
    {
        var tech = await _factory.TechAsync();
        var ticket = ApiFactory.NewTicket();
        break_(ticket);

        var response = await tech.PostAsJsonAsync("/api/tickets", ticket);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("message", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateTicket_TrimsTextAndStartsAsPending()
    {
        var tech = await _factory.TechAsync();
        var request = ApiFactory.NewTicket("  Con espacios  ");

        var response = await tech.PostAsJsonAsync("/api/tickets", request);
        var ticket = await response.Content.ReadFromJsonAsync<Ticket>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Con espacios", ticket!.Title);
        Assert.Equal("Pendiente", ticket.Status);
        Assert.Equal(ApiFactory.TechUser, ticket.CreatedBy);
    }

    [Fact]
    public async Task CreateTicket_StoresMarkupAsPlainText()
    {
        // El servidor no interpreta HTML; la interfaz lo muestra siempre como texto.
        var tech = await _factory.TechAsync();
        var payload = "<script>alert(1)</script>";

        var response = await tech.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket(payload));
        var ticket = await response.Content.ReadFromJsonAsync<Ticket>();

        Assert.Equal(payload, ticket!.Title);
    }

    [Fact]
    public async Task UpdateStatus_RejectsUnknownStatus()
    {
        var tech = await _factory.TechAsync();
        var created = await (await tech.PostAsJsonAsync("/api/tickets", ApiFactory.NewTicket()))
            .Content.ReadFromJsonAsync<Ticket>();

        var response = await tech.PatchAsJsonAsync($"/api/tickets/{created!.Id}/status",
            new StatusRequest { Status = "Inventado" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EditOrChangeStatus_OnMissingTicket_Returns404()
    {
        var tech = await _factory.TechAsync();

        Assert.Equal(HttpStatusCode.NotFound,
            (await tech.PutAsJsonAsync("/api/tickets/99999", ApiFactory.NewTicket())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await tech.PatchAsJsonAsync("/api/tickets/99999/status", new StatusRequest { Status = "Resuelto" })).StatusCode);
    }
}

// Base de datos con 12 tickets conocidos, sembrada UNA vez por clase
// (xUnit crea una instancia nueva de la clase de pruebas por cada prueba).
// 7 "Equipo" (Baja; los 3 primeros pasan a "En proceso") y 5 "Red" (Alta).
public class PaginationFactory : ApiFactory
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var tech = await TechAsync();

        for (var i = 1; i <= 7; i++)
        {
            var t = NewTicket($"Equipo {i}");
            t.Priority = "Baja";
            var created = await (await tech.PostAsJsonAsync("/api/tickets", t)).Content.ReadFromJsonAsync<Ticket>();

            if (i <= 3)
                await tech.PatchAsJsonAsync($"/api/tickets/{created!.Id}/status", new StatusRequest { Status = "En proceso" });
        }

        for (var i = 1; i <= 5; i++)
        {
            var t = NewTicket($"Red {i}");
            t.Priority = "Alta";
            await tech.PostAsJsonAsync("/api/tickets", t);
        }
    }
}

// Paginación, filtros y contadores
public class TicketPaginationTests : IClassFixture<PaginationFactory>
{
    private readonly PaginationFactory _factory;

    public TicketPaginationTests(PaginationFactory factory) => _factory = factory;

    private async Task<TicketPage> GetPageAsync(string query)
    {
        var tech = await _factory.TechAsync();
        return (await tech.GetFromJsonAsync<TicketPage>($"/api/tickets{query}"))!;
    }

    [Fact]
    public async Task List_ReturnsRequestedPageWithMetadata()
    {
        var page2 = await GetPageAsync("?page=2&pageSize=5");

        Assert.Equal(12, page2.Total);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal(2, page2.Page);
        Assert.Equal(5, page2.Items.Count);
    }

    [Fact]
    public async Task List_LastPageHasTheRemainder()
    {
        var page3 = await GetPageAsync("?page=3&pageSize=5");

        Assert.Equal(2, page3.Items.Count);
    }

    [Fact]
    public async Task List_PagesDoNotOverlapAndNewestComesFirst()
    {
        var page1 = await GetPageAsync("?page=1&pageSize=5");
        var page2 = await GetPageAsync("?page=2&pageSize=5");

        Assert.Empty(page1.Items.Select(t => t.Id).Intersect(page2.Items.Select(t => t.Id)));
        Assert.Equal("Red 5", page1.Items[0].Title);
    }

    [Fact]
    public async Task List_ClampsOutOfRangeParameters()
    {
        var beyond = await GetPageAsync("?page=999&pageSize=5");
        var negative = await GetPageAsync("?page=-4&pageSize=5");
        var huge = await GetPageAsync("?pageSize=100000");

        Assert.Equal(3, beyond.Page);
        Assert.Equal(1, negative.Page);
        Assert.Equal(50, huge.PageSize);
    }

    [Fact]
    public async Task List_FiltersByStatusAndPriority()
    {
        var inProgress = await GetPageAsync("?status=En proceso");
        var high = await GetPageAsync("?priority=Alta");

        Assert.Equal(3, inProgress.Total);
        Assert.All(inProgress.Items, t => Assert.Equal("En proceso", t.Status));
        Assert.Equal(5, high.Total);
    }

    [Fact]
    public async Task List_SearchesByTitleRequesterOrId()
    {
        var byTitle = await GetPageAsync("?search=red");
        var byRequester = await GetPageAsync("?search=solicitante");
        var first = (await GetPageAsync("?pageSize=50")).Items.Last();
        var byId = await GetPageAsync($"?search=%23{first.Id}");

        Assert.Equal(5, byTitle.Total);
        Assert.Equal(12, byRequester.Total);
        Assert.Contains(byId.Items, t => t.Id == first.Id);
    }

    [Fact]
    public async Task List_SearchTreatsPercentAsLiteralText()
    {
        // Sin escapar, "%" funcionaría como comodín y devolvería todos los tickets.
        var result = await GetPageAsync("?search=%25");

        Assert.Equal(0, result.Total);
    }

    [Fact]
    public async Task List_StatsIgnoreFiltersAndPagination()
    {
        var filtered = await GetPageAsync("?search=red&page=1&pageSize=2");

        Assert.Equal(12, filtered.Stats.Total);
        Assert.Equal(9, filtered.Stats.Pending);
        Assert.Equal(3, filtered.Stats.InProgress);
        Assert.Equal(0, filtered.Stats.Resolved);
    }
}
