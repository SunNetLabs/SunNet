using System.Runtime.InteropServices;
using SunNet.Hosting;

namespace SunNet.Engine;

/// <summary>The classes a stage may name in its files. A mod adds its own, and a level places them as any other.</summary>
public static unsafe class SceneObjects
{
    private static readonly Dictionary<string, Func<JDrama.TNameRef>> Known = new(StringComparer.Ordinal);
    private static nint _before;

    /// <summary>Makes a class one that stages may name.</summary>
    /// <remarks>
    /// The game makes the object as it loads the stage, then calls its <c>load</c> with what the level has for it. A name the game has
    /// already is replaced. Register in <c>OnLoad</c>: a stage makes its objects as it loads.
    /// </remarks>
    /// <param name="name">The name of the class in the level.</param>
    /// <param name="make">Makes one: <c>() => new MyEnemy()</c>.</param>
    public static void Register(string name, Func<JDrama.TNameRef> make)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(make);
        nint* place = Place();
        if (_before == 0)
        {
            _before = *place;
            WriteProtected(place, (nint)(delegate* unmanaged<nint, nint, nint>)&Make);
            Undo.Note(typeof(SceneObjects), Release);
        }

        Known[name] = make;
    }

    /// <summary>Makes an object of a class as a stage does, one of the game's or of a mod's, without loading anything in it.</summary>
    /// <param name="name">The name of the class in the levels.</param>
    /// <returns>The object, or null when no class has this name.</returns>
    public static JDrama.TNameRef? Make(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return JDrama.TNameRefGen.instance?.getNameRef(name);
    }

    /// <summary>Where the game's table has the function that makes an object from the name of its class.</summary>
    private static nint* Place()
    {
        GameClass.CheckThread();
        nint table = GameProgram.Current.FindSymbol("_ZTV14TMarNameRefGen");
        int slot = GameProgram.Current.GetClass("JDrama::TNameRefGen").Methods.Find(m => m.Name == "getNameRef")?.Slot ?? -1;
        return table != 0 && slot >= 0 ? (nint*)table + 2 + slot
            : throw new EngineException("What makes the objects of a stage is not in this build of the game: the mod needs an update.");
    }

    private static void Release()
    {
        // Another mod may have come after this one: what it calls then goes straight to the game's.
        Known.Clear();
        nint* place = Place();
        if (*place == (nint)(delegate* unmanaged<nint, nint, nint>)&Make)
        {
            WriteProtected(place, _before);
            _before = 0;
        }
    }

    private static void WriteProtected(nint* place, nint value)
    {
        const uint ReadWrite = 4;
        uint before;
        if (VirtualProtect(place, (nuint)sizeof(nint), ReadWrite, &before) == 0)
        {
            throw new EngineException("The game's table of functions cannot be changed.");
        }

        *place = value;
        _ = VirtualProtect(place, (nuint)sizeof(nint), before, &before);
    }

    [DllImport("kernel32")]
    private static extern int VirtualProtect(void* address, nuint size, uint protection, uint* before);

    [UnmanagedCallersOnly]
    private static nint Make(nint generator, nint name)
    {
        try
        {
            GameThread.Enter();
            if (new CString(name).ToString() is { } text && Known.TryGetValue(text, out Func<JDrama.TNameRef>? make))
            {
                JDrama.TNameRef made = make();
                made.GiveAway();
                return GameClass.To(made);
            }
        }
        catch (Exception e)
        {
            Log.Error($"The mod's {new CString(name)} could not be made", e);
        }

        return ((delegate* unmanaged<nint, nint, nint>)_before)(generator, name);
    }
}
