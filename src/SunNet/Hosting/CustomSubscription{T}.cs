using SunNet.Native;

namespace SunNet.Hosting;

/// <summary>A handler of an event of a mod's own.</summary>
internal sealed unsafe class CustomSubscription<T>(GameEventHandler<CustomEventCall<T>> handler) : Subscription
    where T : unmanaged
{
    protected override void Invoke(EventContext* context)
    {
        // Another mod may give another meaning to the same name.
        if (context->Event->Data is null || context->Event->Size < sizeof(T))
        {
            throw new InvalidDataException($"The event carries {context->Event->Size} bytes, and {typeof(T).Name} has {sizeof(T)}.");
        }

        handler(new CustomEventCall<T>(context));
    }
}
