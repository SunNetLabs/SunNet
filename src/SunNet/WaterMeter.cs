using System.Numerics;

namespace SunNet;

/// <summary>The water something still takes before it is beaten.</summary>
/// <param name="Left">How much, 0 when it is beaten.</param>
/// <param name="Most">How much it took at first.</param>
/// <param name="IsOpen">Whether it takes water now.</param>
/// <param name="Wait">The ticks until it takes water again.</param>
/// <param name="Spot">Where the water must go.</param>
/// <param name="SpotRadius">How far round it.</param>
public readonly record struct WaterMeter(int Left, int Most, bool IsOpen, int Wait, Vector3 Spot, float SpotRadius);
