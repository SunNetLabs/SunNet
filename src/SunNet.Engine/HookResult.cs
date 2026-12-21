namespace SunNet.Engine;

/// <summary>What a function of the game returns, as the processor has it.</summary>
public enum HookResult
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>A number, a bool, an address. A value that the caller gives a place for is an address too.</summary>
    Integer,

    /// <summary>A float or a double.</summary>
    Float,
}
