using System.Runtime.InteropServices;

namespace SunNet.Engine.Machine;

/// <summary>What the code of a hook reads. Every mod has its own copy of this library: they know each other's hooks by it, so its layout does not change.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct HookCell
{
    /// <summary>What is before the code of a hook, with the address of its cell after it: "SunHook1".</summary>
    public const long Mark = 0x316B6F6F486E7553;

    /// <summary>What the game calls goes to the mod.</summary>
    public int IsOn;

    /// <summary>A mod has it. One without a mod may be taken again.</summary>
    public int IsTaken;

    /// <summary>The mod's function.</summary>
    public nint Replacement;

    /// <summary>What comes after it: another hook, or the start of the game's function that was moved.</summary>
    public nint Next;

    /// <summary>How many parameters it hands over.</summary>
    public int Parameters;

    /// <summary>What it returns.</summary>
    public HookResult Result;
}
