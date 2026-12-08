using System.Security.Cryptography;
using Api.Filters;
using CrossApp.Contracts;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products")
            .AddEndpointFilter(async (context, next) =>
            {
                try
                {
                    return await next(context);
                }
                catch (DomainException ex)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: ex.Message,
                        type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");
                }
            });

        group.MapGet("/", (
            ICatalogStore store,
            int page = 1,
            int pageSize = 20,
            string? search = null,
            string? sortBy = null,
            string? sortDir = null) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var term = search?.Trim();
            var filtered = string.IsNullOrWhiteSpace(term)
                ? store.List()
                : store.Find(p =>
                    p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));

            var sorted = ApplySort(filtered, sortBy, sortDir).ToList();
            var total = sorted.Count;
            var items = sorted
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(ToResponse)
                .ToList();

            return TypedResults.Ok(new PagedResult<ProductResponse>(items, total));
        });

        group.MapGet("/{id}", Results<Ok<ProductResponse>, NotFound> 
            (string id, ICatalogStore store) =>
                store.GetById(id) is { } found
                    ? TypedResults.Ok(ToResponse(found))
                    : TypedResults.NotFound());

        group.MapPost("/", (SaveProductRequest request, ICatalogStore store) =>
            {
                if (store.Find(p => p.Sku.Equals(request.Sku, StringComparison.OrdinalIgnoreCase)).Count > 0)
                {
                    throw new DomainException($"Товар з артикулом '{request.Sku}' вже існує.");
                }

                var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
                var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
                store.Add(created);
                return TypedResults.Created($"/api/products/{created.Id}", ToResponse(created));
            })
            .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        group.MapPut("/{id}", Results<Ok<ProductResponse>, NotFound>
            (string id, SaveProductRequest request, ICatalogStore store) =>
            {
                if (store.GetById(id) is null)
                    return TypedResults.NotFound();

                var duplicate = store.Find(p => p.Sku.Equals(request.Sku, StringComparison.OrdinalIgnoreCase) && !p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (duplicate.Count > 0)
                {
                    throw new DomainException($"Товар з артикулом '{request.Sku}' вже існує.");
                }

                // PUT замінює стан: get-only поля не мутуємо, створюємо валідний Product з тим самим id.
                var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
                store.Update(replacement);
                return TypedResults.Ok(ToResponse(replacement));
            })
            .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        group.MapDelete("/{id}", Results<NoContent, NotFound>
            (string id, ICatalogStore store) =>
                store.Remove(id)
                    ? TypedResults.NoContent()
                    : TypedResults.NotFound());
    }

    private static ProductResponse ToResponse(Product p) =>
        new(p.Id, p.Sku, p.Name, p.Unit, p.Quantity);

    private static IEnumerable<Product> ApplySort(IEnumerable<Product> source, string? sortBy, string? sortDir)
    {
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return sortBy?.Trim().ToLowerInvariant() switch
        {
            "name" => OrderByDirection(source, p => p.Name, desc, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Sku, StringComparer.OrdinalIgnoreCase),
            "unit" => OrderByDirection(source, p => p.Unit, desc, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Sku, StringComparer.OrdinalIgnoreCase),
            "quantity" => OrderByDirection(source, p => p.Quantity, desc)
                .ThenBy(p => p.Sku, StringComparer.OrdinalIgnoreCase),
            _ => OrderByDirection(source, p => p.Sku, desc, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static IOrderedEnumerable<Product> OrderByDirection<TKey>(
        IEnumerable<Product> source,
        Func<Product, TKey> keySelector,
        bool desc,
        IComparer<TKey>? comparer = null) =>
        desc
            ? source.OrderByDescending(keySelector, comparer)
            : source.OrderBy(keySelector, comparer);
}