using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FieldTrack.Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace FieldTrack.Api.Tests;

// Starts the real API in memory for each test, with its own new database on the shared
// SQL Server, so tests never share data. xUnit makes a new instance of the test class for every test.
[Collection("Api")]
public abstract class ApiTestBase : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly WebApplicationFactory<Program> _factory;
    protected readonly HttpClient Client;

    protected ApiTestBase(SqlServerFixture sql)
    {
        var connectionString = new SqlConnectionStringBuilder(sql.Container.GetConnectionString())
        {
            InitialCatalog = $"FieldTrack_{Guid.NewGuid():N}"
        }.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:FieldTrack", connectionString));
        Client = _factory.CreateClient();
    }

    public virtual Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        Client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    // Registers a user, logs in, and sends the token on every later request from Client.
    protected async Task LogInAsync(string email = "dispatcher@example.com", string password = "correct-horse-1")
    {
        var register = await Client.PostAsJsonAsync("/api/auth/register", new { email, password });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await Client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>(Json))!.Token;

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
