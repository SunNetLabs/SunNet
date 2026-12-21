namespace SunNet.Engine;

/// <summary>A parameter that a method with <see cref="GameCubeHookAttribute"/> gets from a register of the GameCube, as SMS_FROM_GPR does in a mod for it.</summary>
/// <param name="number">The register: 30 is r30.</param>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class RegisterAttribute(int number) : Attribute
{
    /// <summary>The register.</summary>
    public int Number { get; } = number;
}
