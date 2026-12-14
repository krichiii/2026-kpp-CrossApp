using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public sealed class ErrorContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ProblemJson = "application/problem+json";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ErrorContractTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Success_UsesCamelCaseNames()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/products",
            new SaveProductRequest($"CC-{Guid.NewGuid():N}"[..12], "Camel", "шт", 1));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());

        Assert.True(doc.RootElement.TryGetProperty("sku", out _));
        Assert.False(doc.RootElement.TryGetProperty("Sku", out _));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task MissingItem_Returns404ProblemDetails(string method)
    {
        using var req = new HttpRequestMessage(new HttpMethod(method), "/api/v1/products/no-such-id");
        if (method == "PUT")
            req.Content = JsonContent.Create(new SaveProductRequest("X-1", "X", "шт", 1));

        var res = await _client.SendAsync(req);
        var problem = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("Item not found", problem.GetProperty("title").GetString());
        Assert.Equal("Id no-such-id", problem.GetProperty("detail").GetString());
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Invalid_Returns400ValidationProblem_WithErrors()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/products", new SaveProductRequest("", "", "", -1));
        var problem = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(JsonValueKind.Object, problem.GetProperty("errors").ValueKind);
        Assert.True(problem.GetProperty("errors").EnumerateObject().Any());
    }

    [Fact]
    public async Task MalformedJson_Returns400ProblemDetails_NotA500()
    {
        using var body = new StringContent("{\"sku\":", System.Text.Encoding.UTF8, "application/json");
        var res = await _client.PostAsync("/api/v1/products", body);
        var problem = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task DomainException_Returns409ProblemDetails_NotA500()
    {
        var sku = $"DUP-{Guid.NewGuid():N}"[..12];
        await _client.PostAsJsonAsync("/api/v1/products", new SaveProductRequest(sku, "A", "шт", 1));
        var res = await _client.PostAsJsonAsync("/api/v1/products", new SaveProductRequest(sku, "B", "шт", 1));
        var problem = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Contains(sku, problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnhandledException_InProduction_HasNoStackTrace()
    {
        // Ендпоінт /throw існує лише в Development, тому кидаємо виняток через startup filter.
        var prod = _factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.ConfigureServices(s => s.AddTransient<IStartupFilter, ThrowingStartupFilter>());
        }).CreateClient();

        var res = await prod.GetAsync("/__boom");
        var body = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, res.StatusCode);
        Assert.StartsWith(ProblemJson, res.Content.Headers.ContentType?.ToString());
        Assert.DoesNotContain("SecretBoom", body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain("\"exception\"", body);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage res)
    {
        Assert.StartsWith(ProblemJson, res.Content.Headers.ContentType?.ToString());
        return (await res.Content.ReadFromJsonAsync<JsonElement>());
    }

    private sealed class ThrowingStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            // Після маршрутів: сюди доходить лише невідомий шлях, і виняток проходить крізь UseExceptionHandler.
            app.Run(_ => throw new InvalidOperationException("SecretBoom"));
        };
    }
}
