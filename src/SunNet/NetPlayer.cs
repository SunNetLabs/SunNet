using System.Numerics;

namespace SunNet;

/// <summary>A player of a multiplayer game, as they were when they were asked for.</summary>
public sealed record NetPlayer
{
    /// <summary>Their slot, from 0.</summary>
    public required int Slot { get; init; }

    /// <summary>This is a dedicated server, no player.</summary>
    public required bool IsServer { get; init; }

    /// <summary>Their name.</summary>
    public required string Name { get; init; }

    /// <summary>Their character.</summary>
    public required NetCharacter Character { get; init; }

    /// <summary>The colour of their character, for text about them.</summary>
    public required Color Color { get; init; }

    /// <summary>They arrived in the stage. For the host.</summary>
    public required bool IsInStage { get; init; }

    /// <summary>Where they are.</summary>
    public required Vector3 Position { get; init; }

    /// <summary>The way they face, in degrees.</summary>
    public required float Yaw { get; init; }

    /// <summary>What they are in.</summary>
    public required NetPlayerStates States { get; init; }

    /// <summary>The milliseconds to them and back, or null when it is not known.</summary>
    public required int? Ping { get; init; }

    /// <summary>The version of their game, empty when it is not known.</summary>
    public required string GameVersion { get; init; }

    /// <summary>The mod API of their game, 0.0 when it is not known.</summary>
    public required Version ApiVersion { get; init; }

    /// <summary>What they press.</summary>
    public required PadStatus Pad { get; init; }
}
