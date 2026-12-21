using System.Numerics;

namespace SunNet;

/// <summary>An object of the stage, as it was when it was asked for.</summary>
/// <param name="Type">Its actor type.</param>
/// <param name="Kind">The kind the stage gives it, empty when it is no map object.</param>
/// <param name="Position">Where it is.</param>
/// <param name="Rotation">How it is turned about x, y and z, in degrees.</param>
/// <param name="Scale">Its size along x, y and z, 1 as made.</param>
/// <param name="IsAlive">It is in the stage.</param>
/// <param name="IsHidden">It is out of the stage until it is shown.</param>
/// <param name="CopyId">The id of a copy a server mod made, 0 for the stage's own.</param>
public readonly record struct StageObject(
    uint Type, string Kind, Vector3 Position, Vector3 Rotation, Vector3 Scale, bool IsAlive, bool IsHidden, int CopyId);
