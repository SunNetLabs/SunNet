namespace SunNet;

/// <summary>What Mario is doing. The game has more: any number may come.</summary>
public enum MarioStatus : uint
{
    /// <summary>Standing.</summary>
    Standing = 0x0C400201,

    /// <summary>Running.</summary>
    Running = 0x04000440,

    /// <summary>A first jump.</summary>
    Jump = 0x02000880,

    /// <summary>A second jump.</summary>
    SecondJump = 0x02000881,

    /// <summary>A triple jump.</summary>
    TripleJump = 0x00000882,

    /// <summary>A back flip.</summary>
    BackFlip = 0x00000883,

    /// <summary>A long jump.</summary>
    LongJump = 0x00000888,

    /// <summary>Sent up by the rocket nozzle.</summary>
    Rocket = 0x0000088B,

    /// <summary>Landing.</summary>
    Landing = 0x0000088C,

    /// <summary>A dive.</summary>
    Dive = 0x00000891,

    /// <summary>Sliding down a wall.</summary>
    WallSlide = 0x000008A7,

    /// <summary>Swimming.</summary>
    Swimming = 0x000022D2,

    /// <summary>Hanging from an edge.</summary>
    Hanging = 0x3800034B,

    /// <summary>Taking a Shine.</summary>
    ShineGet = 0x00001302,
}
