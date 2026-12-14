using Core.Abstractions;
using Core.Events;

namespace Core.Notifications;

public sealed class CompositeNotificationSink : INotificationSink
{
    private readonly IReadOnlyList<INotificationSink> _sinks;

    public CompositeNotificationSink(IEnumerable<INotificationSink> sinks)
    {
        ArgumentNullException.ThrowIfNull(sinks);
        _sinks = sinks.ToList();
    }

    public void Notify(CatalogChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        foreach (var sink in _sinks)
        {
            sink.Notify(args);
        }
    }
}

