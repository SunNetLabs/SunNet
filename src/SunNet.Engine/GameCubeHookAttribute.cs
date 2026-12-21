namespace SunNet.Engine;

/// <summary>Has the game call a method of the mod at a place inside of one of its functions, where mods for the GameCube change it.</summary>
/// <remarks>
/// <para>A mod for the GameCube puts a call to its own function over an instruction of the game, as <c>SMS_PATCH_BL(0x80254534, onJump)</c> does. The port has no such
/// instructions, but asks at some of these places whether a mod is to be called. It is the way to bring such a mod to the PC:</para>
/// <code>
/// [GameCubeHook(0x80254534)]
/// private void OnJump([Register(30)] TMario mario) => mario.mVel = mario.mVel with { Y = 60 };
/// </code>
/// <para>The method takes and returns what the mod's function did there, the object first. What it read from a register comes with <see cref="RegisterAttribute"/>.
/// Nothing checks it: look at the place in the port's source, under its address.</para>
/// <para>The game's own code does not run there. When the method throws, the log says so, and the game's own code is back.</para>
/// <para>For an instruction that another replaces, see <see cref="GameCubePatch.Word"/>.</para>
/// </remarks>
/// <param name="address">The address of the instruction, in the American game (GMSE01).</param>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class GameCubeHookAttribute(uint address) : Attribute
{
    /// <summary>The address of the instruction, in the American game.</summary>
    public uint Address { get; } = address;
}
