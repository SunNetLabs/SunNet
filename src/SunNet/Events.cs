using SunNet.Hosting;

namespace SunNet;

public static partial class Events
{
    /// <summary>Adds a handler at a chosen place among those of every mod: <c>Events.Subscribe((PlayerJumpEvent e) => ..., EventPriority.Late)</c>.</summary>
    /// <remarks>Added while a handler runs, it hears of what happens once that one is over.</remarks>
    /// <param name="handler">Called each time the event happens.</param>
    /// <param name="priority">The lowest runs first. <see cref="EventPriority.Monitor"/> is for handlers that change nothing.</param>
    /// <typeparam name="TEvent">The event.</typeparam>
    /// <returns>Dispose of it to remove the handler.</returns>
    public static IDisposable Subscribe<TEvent>(GameEventHandler<TEvent> handler, EventPriority priority = EventPriority.Normal)
        where TEvent : IGameEvent<TEvent>, allows ref struct
    {
        ArgumentNullException.ThrowIfNull(handler);
        return Subscription.Add(new Subscription<TEvent>(handler), TEvent.Id, priority);
    }
}
