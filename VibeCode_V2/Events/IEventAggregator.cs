namespace VibeCode_V2.Events;

public interface IEventAggregator
{
    IDisposable Subscribe<TEvent>(Action<TEvent> handler);
    void Publish<TEvent>(TEvent message);
}
