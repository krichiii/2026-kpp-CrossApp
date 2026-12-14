using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public sealed class ApiVersioningTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_V1Products_ReturnsOk()
    {
        var res = await _client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Get_UnversionedProducts_ReturnsNotFound()
    {
        // Маршрут без версії не існує: клієнт завжди явно обирає версію контракту.
        var res = await _client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Post_V1_ReturnsLocationInSameVersion()
    {
        var sku = $"VER-{Guid.NewGuid():N}"[..12].ToUpperInvariant();

        var res = await _client.PostAsJsonAsync("/api/v1/products", new SaveProductRequest(sku, "Версіонування", "шт", 1));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/v1/products/{created.Id}", res.Headers.Location?.OriginalString);
    }
}
