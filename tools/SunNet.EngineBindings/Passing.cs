namespace SunNet.EngineBindings;

/// <summary>How a type goes between C# and the game's functions. In the texts, $ stands for the name of the value.</summary>
/// <param name="Type">What a mod sees.</param>
/// <param name="Native">What the game's function takes, always a number.</param>
/// <param name="ToNative">Makes the number of the value.</param>
/// <param name="ToManaged">Makes the value of the number.</param>
internal sealed record Passing(string Type, string Native, string ToNative, string ToManaged)
{
    /// <summary>What comes before the call, when the value needs a place in memory.</summary>
    public string Before { get; init; } = "";

    /// <summary>Returned in memory that the caller gives.</summary>
    public bool IsHidden { get; init; }

    /// <summary>What a mod writes before the value it gives.</summary>
    public string Modifier { get; init; } = "";
}
