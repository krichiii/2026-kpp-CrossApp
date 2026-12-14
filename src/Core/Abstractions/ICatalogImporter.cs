using Core.Domain;

namespace Core.Abstractions;

public interface ICatalogImporter
{
    Task<IReadOnlyList<Product>> LoadAsync(string path, IProgress<int>? progress = null, CancellationToken ct = default);
    IAsyncEnumerable<Product> LoadStreamAsync(string path, IProgress<int>? progress = null, CancellationToken ct = default);
}
