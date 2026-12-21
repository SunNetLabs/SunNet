namespace SunNet.Native;

/// <summary>An event while its handler runs: what the game sent, and the answer.</summary>
internal unsafe struct EventContext
{
    /// <summary>What the game sent.</summary>
    public SmsEvent* Event;

    /// <summary>What the game is answered.</summary>
    public int Answer;
}
