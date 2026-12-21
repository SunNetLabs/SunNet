namespace SunNet.Hosting;

/// <summary>The handlers += added to an event, for -= to find them again.</summary>
internal static class EventHandlers<TEvent>
    where TEvent : IGameEvent<TEvent>, allows ref struct
{
    private static readonly List<(GameEventHandler<TEvent> Handler, IDisposable Subscription)> Added = [];

    public static void Add(GameEventHandler<TEvent> handler) => Added.Add((handler, Events.Subscribe(handler)));

    public static void Remove(GameEventHandler<TEvent> handler)
    {
        int index = Added.FindLastIndex(a => a.Handler == handler);
        if (index >= 0)
        {
            Added[index].Subscription.Dispose();
            Added.RemoveAt(index);
        }
    }
}
