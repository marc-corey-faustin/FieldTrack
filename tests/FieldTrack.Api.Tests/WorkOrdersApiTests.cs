using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FieldTrack.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FieldTrack.Api.Tests;

// Integration tests: start the real API in memory and call it over HTTP.
// Each test gets its own throwaway SQLite file, so tests never share data.
public class WorkOrdersApiTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"fieldtrack-test-{Guid.NewGuid()}.db");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public WorkOrdersApiTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:FieldTrack", $"Data Source={_dbPath};Pooling=False"));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        File.Delete(_dbPath);
    }

    private async Task<WorkOrder> CreateAsync(string title = "Fix leaking water heater")
    {
        var response = await _client.PostAsJsonAsync("/api/work-orders",
            new { title, address = "123 Main St, Columbia, MD" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<WorkOrder>(Json))!;
    }

    private Task<HttpResponseMessage> ChangeStatusAsync(int id, string status) =>
        _client.PatchAsJsonAsync($"/api/work-orders/{id}/status", new { status });

    private Task<HttpResponseMessage> AssignAsync(WorkOrder order, int? technicianId) =>
        _client.PutAsJsonAsync($"/api/work-orders/{order.Id}",
            new { order.Title, order.Description, order.Address, technicianId });

    private async Task<Technician> CreateTechnicianAsync(string name = "Jordan Lee")
    {
        var response = await _client.PostAsJsonAsync("/api/technicians", new { name, phone = "410-555-0100" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Technician>(Json))!;
    }

    [Fact]
    public async Task Create_returns_201_with_location_and_open_status()
    {
        var response = await _client.PostAsJsonAsync("/api/work-orders",
            new { title = "Replace breaker", address = "9 Oak Ave" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<WorkOrder>(Json);
        Assert.Equal(WorkOrderStatus.Open, created!.Status);
    }

    [Fact]
    public async Task Create_without_title_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/work-orders",
            new { title = "", address = "9 Oak Ave" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_missing_work_order_returns_404()
    {
        var response = await _client.GetAsync("/api/work-orders/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Work_order_can_go_from_open_to_completed()
    {
        var order = await CreateAsync();
        var jordan = await CreateTechnicianAsync("Jordan Lee");

        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(order, jordan.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ChangeStatusAsync(order.Id, "Assigned")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ChangeStatusAsync(order.Id, "InProgress")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ChangeStatusAsync(order.Id, "Completed")).StatusCode);

        var saved = await _client.GetFromJsonAsync<WorkOrder>($"/api/work-orders/{order.Id}", Json);
        Assert.Equal(WorkOrderStatus.Completed, saved!.Status);
        Assert.Equal("Jordan Lee", saved.Technician!.Name);
        Assert.NotNull(saved.CompletedAt);
    }

    [Fact]
    public async Task Times_come_back_as_utc_after_saving()
    {
        var order = await CreateAsync();

        var saved = await _client.GetFromJsonAsync<WorkOrder>($"/api/work-orders/{order.Id}", Json);

        Assert.Equal(DateTimeKind.Utc, saved!.CreatedAt.Kind);
    }

    [Fact]
    public async Task Skipping_a_step_returns_409()
    {
        var order = await CreateAsync();

        var response = await ChangeStatusAsync(order.Id, "Completed");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_status_returns_400()
    {
        var order = await CreateAsync();

        var response = await ChangeStatusAsync(order.Id, "Done");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Completed_work_order_cannot_be_edited()
    {
        var order = await CreateAsync();
        var jordan = await CreateTechnicianAsync("Jordan Lee");
        var sam = await CreateTechnicianAsync("Sam Ortiz");
        await AssignAsync(order, jordan.Id);
        await ChangeStatusAsync(order.Id, "Assigned");
        await ChangeStatusAsync(order.Id, "InProgress");
        await ChangeStatusAsync(order.Id, "Completed");

        var response = await AssignAsync(order, sam.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task List_can_filter_by_status()
    {
        var open = await CreateAsync("Open job");
        var cancelled = await CreateAsync("Cancelled job");
        await ChangeStatusAsync(cancelled.Id, "Cancelled");

        var result = await _client.GetFromJsonAsync<List<WorkOrder>>("/api/work-orders?status=Open", Json);

        Assert.Single(result!);
        Assert.Equal(open.Id, result![0].Id);
    }

    [Fact]
    public async Task Delete_removes_the_work_order()
    {
        var order = await CreateAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/work-orders/{order.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/work-orders/{order.Id}")).StatusCode);
    }

    [Fact]
    public async Task Create_technician_returns_201()
    {
        var response = await _client.PostAsJsonAsync("/api/technicians", new { name = "Jordan Lee" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Assigning_unknown_technician_returns_400()
    {
        var order = await CreateAsync();

        var response = await AssignAsync(order, 999);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task In_progress_work_order_cannot_lose_its_technician()
    {
        var order = await CreateAsync();
        var jordan = await CreateTechnicianAsync();
        await AssignAsync(order, jordan.Id);
        await ChangeStatusAsync(order.Id, "Assigned");
        await ChangeStatusAsync(order.Id, "InProgress");

        var response = await AssignAsync(order, null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Technician_work_orders_lists_only_their_jobs_with_that_status()
    {
        var jordan = await CreateTechnicianAsync("Jordan Lee");
        var sam = await CreateTechnicianAsync("Sam Ortiz");
        var jordanOpen = await CreateAsync("Jordan open job");
        var jordanCancelled = await CreateAsync("Jordan cancelled job");
        var samOpen = await CreateAsync("Sam open job");
        await AssignAsync(jordanOpen, jordan.Id);
        await AssignAsync(jordanCancelled, jordan.Id);
        await AssignAsync(samOpen, sam.Id);
        await ChangeStatusAsync(jordanCancelled.Id, "Cancelled");

        var result = await _client.GetFromJsonAsync<List<WorkOrder>>(
            $"/api/technicians/{jordan.Id}/work-orders?status=Open", Json);

        Assert.Single(result!);
        Assert.Equal(jordanOpen.Id, result![0].Id);
    }

    [Fact]
    public async Task Work_orders_for_missing_technician_returns_404()
    {
        var response = await _client.GetAsync("/api/technicians/999/work-orders");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
