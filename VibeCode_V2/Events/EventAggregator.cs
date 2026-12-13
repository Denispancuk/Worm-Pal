namespace VibeCode_V2.Events;

public sealed class EventAggregator : IEventAggregator
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = [];
    private readonly object _sync = new();

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        lock (_sync)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out var handlers))
            {
                handlers = [];
                _handlers[typeof(TEvent)] = handlers;
            }

            handlers.Add(handler);
        }

        return new Subscription(() => Remove(handler));
    }

    public void Publish<TEvent>(TEvent message)
    {
        Delegate[] handlers;
        lock (_sync)
        {
            handlers = _handlers.TryGetValue(typeof(TEvent), out var current) ? current.ToArray() : [];
        }

        foreach (var handler in handlers.Cast<Action<TEvent>>())
        {
            handler(message);
        }
    }

    private void Remove<TEvent>(Action<TEvent> handler)
    {
        lock (_sync)
        {
            if (_handlers.TryGetValue(typeof(TEvent), out var handlers))
            {
                handlers.Remove(handler);
                if (handlers.Count == 0)
                {
                    _handlers.Remove(typeof(TEvent));
                }
            }
        }
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        private Action? _dispose = dispose;

        public void Dispose() => Interlocked.Exchange(ref _dispose, null)?.Invoke();
    }
}
