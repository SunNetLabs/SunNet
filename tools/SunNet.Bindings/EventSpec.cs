namespace SunNet.Bindings;

/// <summary>An event: its name after SMS_EV_, its payload's struct, what refusing it means, and the fields a handler may change.</summary>
internal sealed record EventSpec(string Id, string? Payload = null, EventAnswer Answer = EventAnswer.None, params string[] Changeable)
{
    public string Name => Naming.Pascal(Id);
}
