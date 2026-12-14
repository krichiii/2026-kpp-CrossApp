using System.Security.Cryptography;
using Api.Filters;
using Core;
using Core.Abstractions;
using Core.Domain;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
namespace Api.Endpoints;

public static class ProductEndpoints
{
    /// Мапить ендпоінти товарів відносно переданої групи. Префікс версії (/api/v1)
    /// задає викликач, тож той самий набір можна змонтувати і під /api/v2.
    public static RouteGroupBuilder MapProducts(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/products")
            .WithTags("Products");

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

        group.MapGet("/{id}", Results<Ok<ProductResponse>, ProblemHttpResult>
            (string id, ICatalogStore store) =>
                store.GetById(id) is { } found
                    ? TypedResults.Ok(ToResponse(found))
                    : NotFoundProblem(id));

        group.MapPost("/", (SaveProductRequest request, ICatalogStore store, HttpRequest http) =>
            {
                if (store.Find(p => p.Sku.Equals(request.Sku, StringComparison.OrdinalIgnoreCase)).Count > 0)
                {
                    throw new DomainException($"Товар з артикулом '{request.Sku}' вже існує.");
                }

                var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
                var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
                store.Add(created);
                // Location будуємо від фактичного шляху запиту, щоб він лишався в тій самій версії API.
                var location = $"{http.PathBase}{http.Path.Value?.TrimEnd('/')}/{created.Id}";
                return TypedResults.Created(location, ToResponse(created));
            })
            .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        group.MapPut("/{id}", Results<Ok<ProductResponse>, ProblemHttpResult>
            (string id, SaveProductRequest request, ICatalogStore store) =>
            {
                if (store.GetById(id) is null)
                    return NotFoundProblem(id);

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

        group.MapDelete("/{id}", Results<NoContent, ProblemHttpResult>
            (string id, ICatalogStore store) =>
                store.Remove(id)
                    ? TypedResults.NoContent()
                    : NotFoundProblem(id));

        return group;
    }

    private static ProblemHttpResult NotFoundProblem(string id) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: $"Id {id}");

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
