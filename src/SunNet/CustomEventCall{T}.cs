using SunNet.Native;

namespace SunNet;

/// <summary>What a handler of a <see cref="CustomEvent{T}"/> is told. Good for the call only.</summary>
/// <typeparam name="T">What the event carries.</typeparam>
public readonly unsafe ref struct CustomEventCall<T>
    where T : unmanaged
{
    private readonly EventContext* _context;

    internal CustomEventCall(EventContext* context) => _context = context;

    /// <summary>What the event carries. What is changed of it is seen by the next handlers and by the mod that raised it.</summary>
    public ref T Data => ref *(T*)_context->Event->Data;

    /// <summary>A handler before this one cancelled it.</summary>
    public bool IsCancelled => _context->Event->Cancelled != 0;

    /// <summary>Asks the mod that raised it not to go on.</summary>
    public void Cancel() => _context->Answer = SmsConstants.Cancel;
}
