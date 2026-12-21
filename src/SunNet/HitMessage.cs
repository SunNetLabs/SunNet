namespace SunNet;

/// <summary>How an object was hit. The game has more: any number may come.</summary>
public enum HitMessage : uint
{
    /// <summary>Stomped.</summary>
    Stomped = 0x0,

    /// <summary>Ground-pounded.</summary>
    GroundPounded = 0x1,

    /// <summary>Pushed up from below.</summary>
    PushedUp = 0x2,

    /// <summary>Hit by a super ground pound.</summary>
    SuperGroundPounded = 0x3,

    /// <summary>Taken in hand.</summary>
    Taken = 0x4,

    /// <summary>Put down.</summary>
    PutDown = 0x6,

    /// <summary>Thrown.</summary>
    Thrown = 0x7,

    /// <summary>Given an electric shock.</summary>
    Shocked = 0x9,

    /// <summary>Punched.</summary>
    Punched = 0xC,

    /// <summary>Touched.</summary>
    Touched = 0xE,

    /// <summary>Sprayed with water.</summary>
    Sprayed = 0xF,
}
