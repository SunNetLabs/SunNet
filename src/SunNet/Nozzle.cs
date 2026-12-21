namespace SunNet;

/// <summary>The nozzles of FLUDD.</summary>
public enum Nozzle
{
    /// <summary>No nozzle: what a nozzle's box comes from.</summary>
    None = -1,

    /// <summary>The spray, always there.</summary>
    Spray = 0,

    /// <summary>The rocket nozzle.</summary>
    Rocket = 1,

    /// <summary>The underwater nozzle.</summary>
    Underwater = 2,

    /// <summary>Yoshi's juice.</summary>
    Yoshi = 3,

    /// <summary>The hover nozzle.</summary>
    Hover = 4,

    /// <summary>The turbo nozzle.</summary>
    Turbo = 5,
}
