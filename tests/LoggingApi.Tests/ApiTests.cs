using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LoggingApi.Data;
using LoggingApi.Dtos;
using LoggingApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoggingApi.Tests;

// აპი ეშვება მეხსიერებაში; SQL Server-ის ნაცვლად InMemory ბაზა
public class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "tests-" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_dbName));
        });
    }
}

public class ApiTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public ApiTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<HttpClient> LoginAsync(string user = "admin", string password = "admin123")
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { UserName = user, Password = password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private List<ActionLog> ActionLogs()
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().ActionLogs.AsNoTracking().ToList();
    }

    [Fact]
    public async Task Crud_WritesCreateUpdateDelete_ToActionLog()
    {
        var client = await LoginAsync("lika", "lika123");

        // Create -> 201
        var created = await client.PostAsJsonAsync("/api/products", new ProductRequest { Name = "Laptop", Price = 2500, Quantity = 3 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<ProductResponse>();

        // Read -> 200
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/products/{product!.Id}")).StatusCode);

        // Update -> 204
        var updated = await client.PutAsJsonAsync($"/api/products/{product.Id}", new ProductRequest { Name = "Laptop Pro", Price = 3000, Quantity = 2 });
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);

        // Delete -> 204, მერე 404
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/products/{product.Id}")).StatusCode);

        var logs = ActionLogs().Where(l => l.UserId == "lika").Select(l => l.Action).ToList();
        Assert.Contains(ActionTypes.Login, logs);
        Assert.Contains(ActionTypes.Create, logs);
        Assert.Contains(ActionTypes.Update, logs);
        Assert.Contains(ActionTypes.Delete, logs);

        var createLog = ActionLogs().First(l => l.UserId == "lika" && l.Action == ActionTypes.Create);
        Assert.Equal("Product", createLog.EntityName);
        Assert.Contains("Laptop", createLog.Description);
    }

    [Fact]
    public async Task FailedLogin_Returns401_AndIsLogged()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { UserName = "hacker", Password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(ActionLogs(), l => l.UserId == "hacker" && l.Action == ActionTypes.LoginFailed);
    }

    [Fact]
    public async Task WriteWithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new ProductRequest { Name = "X", Price = 1, Quantity = 1 });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidProduct_Returns400()
    {
        var client = await LoginAsync();
        var response = await client.PostAsJsonAsync("/api/products", new ProductRequest { Name = "", Price = -5 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetails()
    {
        var response = await _client.GetAsync("/api/diagnostics/error");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ActionLogs_Endpoint_ReturnsEntries()
    {
        var client = await LoginAsync();
        var logs = await client.GetFromJsonAsync<List<ActionLogResponse>>("/api/action-logs?userId=admin");

        Assert.NotNull(logs);
        Assert.Contains(logs, l => l.Action == ActionTypes.Login);
    }
}
