using System.Runtime.CompilerServices;
using Core.Abstractions;
using Core.Domain;
using Core.Events;

namespace Core.Services;

public sealed class CatalogService(ICatalogStore store, INotificationSink? sink = null)
{
    private readonly ICatalogStore _store = store ?? throw new
        ArgumentNullException(nameof(store));
    private readonly INotificationSink? _sink = sink;

    public event EventHandler<CatalogChangedEventArgs>? Changed;

    private void OnChanged(Product p, CatalogChangeKind kind, int delta)
    {
        var args = new CatalogChangedEventArgs(p.Id, kind, delta, p.Quantity);
        _sink?.Notify(args);
        Changed?.Invoke(this, args);
    }

    public Product Add(string sku, string name, string unit, int quantity)
    {
        var product = Product.Create(Guid.NewGuid().ToString("N")[..8], sku, name, unit, quantity);
        _store.Add(product);
        OnChanged(product, CatalogChangeKind.Added, quantity); // після зміни, не до
        return product;
    }
    public void Receive(string id, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Кількість приходу має бути більшою за нуль", nameof(quantity));
        var product = _store.GetById(id)
            ?? throw new InvalidOperationException($"Немає запису з id={id}.");
        product.RegisterArrival(quantity); // якщо верхній рядок кине виняток – події не буде
        _store.Update(product);
        OnChanged(product, CatalogChangeKind.Received, quantity);
    }

    public async IAsyncEnumerable<Product> ImportStreamAsync(
        ICatalogImporter importer,
        string path,
        IProgress<int>? progress = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        await foreach (var item in importer.LoadStreamAsync(path, progress, ct).WithCancellation(ct))
        {
            if (_store.GetById(item.Id) is not null) continue; // ідемпотентність імпорту
            _store.Add(item);
            OnChanged(item, CatalogChangeKind.Added, item.Quantity);
            yield return item;
        }
    }

    public async Task<int> ImportAsync(
        ICatalogImporter importer,
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var items = await importer.LoadAsync(path, progress, ct);
        var added = 0;
        progress?.Report(0);

        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var item = items[i];
            if (_store.GetById(item.Id) is null)
            {
                _store.Add(item);
                OnChanged(item, CatalogChangeKind.Added, item.Quantity);
                added++;
            }

            var percent = items.Count > 0 ? (int)Math.Round((i + 1) * 100.0 / items.Count) : 100;
            progress?.Report(percent);
        }

        return added;
    }
}
