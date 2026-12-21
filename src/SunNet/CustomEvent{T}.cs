using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>An event of a mod's own, that every mod may hear of.</summary>
/// <param name="name">Its name, the same in every mod: "author.mod.event".</param>
/// <typeparam name="T">What its handlers are told: numbers and structs of numbers.</typeparam>
public sealed unsafe class CustomEvent<T>(string name)
    where T : unmanaged
{
    /// <summary>Its name.</summary>
    public string Name { get; } = name;

    // Asked for once the game is there: an event may be a static field of the mod.
    private uint Id
    {
        get
        {
            if (field == 0)
            {
                fixed (byte* text = NativeText.Bytes(Name))
                {
                    field = Table->Core->EventId(text);
                }
            }

            return field;
        }
    }

    /// <summary>Adds a handler.</summary>
    /// <param name="handler">Called each time the event is raised.</param>
    /// <param name="priority">The lowest runs first.</param>
    /// <returns>Dispose of it to remove the handler.</returns>
    public IDisposable Subscribe(GameEventHandler<CustomEventCall<T>> handler, EventPriority priority = EventPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return Subscription.Add(new CustomSubscription<T>(handler), (EventId)Id, priority);
    }

    /// <summary>Tells every handler.</summary>
    /// <param name="data">What they are told. Its changes are theirs.</param>
    /// <returns>Whether one cancelled it.</returns>
    public bool Raise(ref T data)
    {
        fixed (T* payload = &data)
        {
            return Table->Core->Emit(Self, Id, payload, (uint)sizeof(T)) != 0;
        }
    }

    /// <summary>Tells every handler.</summary>
    /// <param name="data">What they are told.</param>
    /// <returns>Whether one cancelled it.</returns>
    public bool Raise(T data) => Raise(ref data);
}
