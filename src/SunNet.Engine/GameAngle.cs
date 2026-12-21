namespace SunNet.Engine;

/// <summary>The angles the game keeps in 16 bits: a full turn is 65536, and going past it starts again by itself.</summary>
public static class GameAngle
{
    private const float Unit = 360f / 65536;

    /// <summary>In degrees, -180 to 180.</summary>
    /// <param name="angle">The game's angle.</param>
    public static float ToDegrees(short angle) => angle * Unit;

    /// <summary>In radians, -π to π.</summary>
    /// <param name="angle">The game's angle.</param>
    public static float ToRadians(short angle) => angle * (MathF.Tau / 65536);

    /// <summary>The game's angle for one in degrees.</summary>
    /// <param name="degrees">Any angle: 370 is 10.</param>
    public static short FromDegrees(float degrees) => unchecked((short)(int)MathF.Round(degrees / Unit % 65536));

    /// <summary>The game's angle for one in radians.</summary>
    /// <param name="radians">Any angle.</param>
    public static short FromRadians(float radians) => FromDegrees(radians * (180 / MathF.PI));
}
