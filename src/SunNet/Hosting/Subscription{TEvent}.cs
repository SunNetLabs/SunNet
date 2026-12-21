using SunNet.Native;

namespace SunNet.Hosting;

/// <summary>A handler of one kind of event.</summary>
internal sealed unsafe class Subscription<TEvent>(GameEventHandler<TEvent> handler) : Subscription
    where TEvent : IGameEvent<TEvent>, allows ref struct
{
    protected override void Invoke(EventContext* context) => handler(TEvent.Create(context));
}
