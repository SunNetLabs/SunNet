namespace SunNet;

/// <summary>The ground at a place, as Mario finds it.</summary>
/// <param name="Floor">The height of the floor below.</param>
/// <param name="FloorType">The game's number for what the floor is made of.</param>
/// <param name="IsWater">The floor is the surface of water.</param>
/// <param name="WaterSurface">The height of the water over the place, or null.</param>
/// <param name="Roof">The height of the roof above, very high when there is none.</param>
public readonly record struct Ground(float Floor, uint FloorType, bool IsWater, float? WaterSurface, float Roof);
