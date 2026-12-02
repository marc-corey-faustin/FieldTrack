using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FieldTrack.Api.Contracts;

namespace FieldTrack.Api.Tests;

public class AuthApiTests(SqlServerFixture sql) : ApiTestBase(sql)
{
    [Fact]
    public async Task Work_orders_without_a_token_returns_401()
    {
        var response = await Client.GetAsync("/api/work-orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Technicians_without_a_token_returns_401()
    {
        var response = await Client.PostAsJsonAsync("/api/technicians", new { name = "Jordan Lee" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Made_up_token_returns_401()
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-token");

        var response = await Client.GetAsync("/api/work-orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logged_in_user_can_list_work_orders()
    {
        await LogInAsync();

        var response = await Client.GetAsync("/api/work-orders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_a_token_that_expires_in_about_an_hour()
    {
        await Client.PostAsJsonAsync("/api/auth/register", new { email = "a@example.com", password = "long-enough-1" });

        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "a@example.com", password = "long-enough-1" });
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>(Json);

        Assert.False(string.IsNullOrEmpty(body!.Token));
        Assert.InRange(body.ExpiresAt, DateTime.UtcNow.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
    }

    [Fact]
    public async Task Wrong_password_returns_401()
    {
        await Client.PostAsJsonAsync("/api/auth/register", new { email = "a@example.com", password = "long-enough-1" });

        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "a@example.com", password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_email_returns_401()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@example.com", password = "long-enough-1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registering_the_same_email_twice_returns_409()
    {
        await Client.PostAsJsonAsync("/api/auth/register", new { email = "a@example.com", password = "long-enough-1" });

        var response = await Client.PostAsJsonAsync("/api/auth/register", new { email = "A@Example.com", password = "long-enough-2" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", "long-enough-1")]
    [InlineData("a@example.com", "short")]
    public async Task Register_with_bad_input_returns_400(string email, string password)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new { email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
