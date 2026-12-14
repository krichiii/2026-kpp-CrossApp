using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    public async Task<List<ProductResponse>> ListAsync(
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
    {
        var query = new List<string> { "pageSize=100" };
        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(sortBy))
            query.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        if (!string.IsNullOrWhiteSpace(sortDir))
            query.Add($"sortDir={Uri.EscapeDataString(sortDir)}");

        var result = await http.GetFromJsonAsync<PagedResult<ProductResponse>>($"api/products?{string.Join("&", query)}", ct);
        return result?.Items.ToList() ?? [];
    }

    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ProductResponse>(ct);
        return dto is null
            ? null
            : new ProductModel
            {
                Id = dto.Id,
                Sku = dto.Sku,
                Name = dto.Name,
                Unit = dto.Unit,
                Quantity = dto.Quantity
            };
    }

    public Task<ApiResult> CreateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", ToRequest(model), ct);

    public Task<ApiResult> UpdateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(model.Id)}", ToRequest(model), ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/products/{Uri.EscapeDataString(id)}", ct);
            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return await ToErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private static SaveProductRequest ToRequest(ProductModel model) =>
        new(model.Sku, model.Name, model.Unit, model.Quantity);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, SaveProductRequest payload, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(payload) };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return await ToErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    // Повідомлення беремо лише з тіла ProblemDetails (RFC 9457), а не з тексту винятку чи сирого тіла.
    private static async Task<ApiResult> ToErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var problem = await ReadProblemAsync(response, ct);
        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => new ApiResult(false,
                problem?.Detail ?? problem?.Title ?? "Дані не пройшли перевірку.", problem?.Errors),
            HttpStatusCode.NotFound => new ApiResult(false,
                "Запис не знайдено — можливо, його вже видалили."),
            HttpStatusCode.Conflict => new ApiResult(false,
                problem?.Detail ?? problem?.Title ?? "Конфлікт бізнес-правила."),
            _ => new ApiResult(false,
                problem?.Title ?? $"Сервер повернув {(int)response.StatusCode}.")
        };
    }

    private static async Task<ValidationProblemResponse?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
        }
        catch
        {
            return null;
        }
    }
}
