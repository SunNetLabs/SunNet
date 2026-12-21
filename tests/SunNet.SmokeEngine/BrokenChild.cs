using System.Numerics;
using SunNet.Engine;

namespace SunNet.SmokeEngine;

/// <summary>Has what it overrides, and what the class between it and the game's does.</summary>
internal sealed class BrokenChild : Broken
{
    public override Vector3 getFocalPoint() => new(1, 2, 3);

    public override float getGravityY() => base.getGravityY() + 1;
}
