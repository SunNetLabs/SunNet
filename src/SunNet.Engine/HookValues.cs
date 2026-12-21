using System.ComponentModel;

namespace SunNet.Engine;

/// <summary>Values between C# and the game's functions, for the code that SunNet.Generators writes: mods have no use for it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static unsafe class HookValues
{
    /// <summary>The address of an object, 0 for null.</summary>
    /// <param name="of">The object.</param>
    public static nint To(GameClass? of) => GameClass.To(of);

    /// <summary>The object at an address, null for 0.</summary>
    /// <typeparam name="T">Its class.</typeparam>
    /// <param name="address">The address.</param>
    public static T At<T>(nint address)
        where T : GameClass, IGameClass<T> => GameClass.At<T>(address)!;

    /// <summary>A place for a value the game returns.</summary>
    /// <typeparam name="T">Its class.</typeparam>
    public static T Blank<T>()
        where T : GameClass, IGameClass<T> => GameClass.Blank<T>();

    /// <summary>A copy of a value.</summary>
    /// <typeparam name="T">Its class.</typeparam>
    /// <param name="from">Where it is.</param>
    public static T Copy<T>(nint from)
        where T : GameClass, IGameClass<T> => GameClass.Copy<T>(from);

    /// <summary>A place that lasts a while for a value.</summary>
    /// <typeparam name="T">Its type.</typeparam>
    /// <param name="value">The value.</param>
    public static nint Keep<T>(T value)
        where T : unmanaged => GameClass.Keep(value);

    /// <summary>Memory for a value.</summary>
    /// <param name="value">The value.</param>
    public static nint Allocate(GameClass value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.AllocateValue();
    }

    /// <summary>The bytes of a value.</summary>
    /// <param name="value">The value.</param>
    public static int SizeOf(GameClass value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Layout.Size;
    }

    /// <summary>Copies a value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="to">Where to.</param>
    public static void Write(GameClass value, nint to)
    {
        ArgumentNullException.ThrowIfNull(value);
        value.CopyTo((byte*)to);
    }
}
