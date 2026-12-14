using System.Runtime.CompilerServices;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class JsonCatalogImporter : ICatalogImporter
{
    public async IAsyncEnumerable<Product> LoadStreamAsync(
        string path,
        IProgress<int>? progress = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var length = stream.Length;
        progress?.Report(0);

        var index = 0;
        await foreach (var dto in JsonSerializer.DeserializeAsyncEnumerable<ProductDto>(stream, cancellationToken: ct))
        {
            index++;
            if (dto is null) continue;

            Product product;
            try
            {
                product = Product.FromDto(dto);
            }
            catch (ArgumentException ex)
            {
                throw new DomainException($"Запис {index}: {ex.Message}", ex);
            }

            if (length > 0)
            {
                var percent = (int)Math.Clamp(stream.Position * 100 / length, 0, 100);
                progress?.Report(percent);
            }

            yield return product;
        }

        progress?.Report(100);
    }

    public async Task<IReadOnlyList<Product>> LoadAsync(
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        var result = new List<Product>();
        await foreach (var product in LoadStreamAsync(path, progress, ct).WithCancellation(ct))
        {
            result.Add(product);
        }
        return result;
    }
}
