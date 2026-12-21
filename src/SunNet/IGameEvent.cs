using SunNet.Native;

namespace SunNet;

/// <summary>What the handlers of an event are told.</summary>
/// <typeparam name="TSelf">The event.</typeparam>
public interface IGameEvent<TSelf>
    where TSelf : IGameEvent<TSelf>, allows ref struct
{
    /// <summary>The event's number.</summary>
    static abstract EventId Id { get; }

    internal static abstract unsafe TSelf Create(EventContext* context);
}
