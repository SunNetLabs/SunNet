namespace SunNet.Bindings;

/// <summary>What a handler may answer to an event.</summary>
internal enum EventAnswer
{
    /// <summary>Nothing: it only hears of it.</summary>
    None,

    /// <summary>It may cancel what is about to happen; later handlers still hear of it.</summary>
    Cancel,

    /// <summary>It may take the event for itself: later handlers and the game do not see it.</summary>
    Consume,
}
