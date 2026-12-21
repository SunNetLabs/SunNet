using SunNet.Engine.Machine;
using SunNet.Hosting;

namespace SunNet.Engine;

/// <summary>Has the game call a function of the mod in place of one of its own. <see cref="HookAttribute"/> is the easy way; this one takes addresses.</summary>
/// <remarks>
/// Several mods may hook one function: the last that came is called first, and what it calls as the original is the one before. When the mod goes, so do its hooks.
/// </remarks>
public sealed unsafe class NativeHook
{
    private static readonly List<NativeHook> Known = [];

    private HookCell* _cell;

    private NativeHook(HookCell* cell) => _cell = cell;

    /// <summary>What to call for the game's own function, or for the hook of the mod that came before. It stays good after the hook is gone.</summary>
    public nint Original => _cell->Next;

    /// <summary>The game calls the mod's function. False lets the game's own through.</summary>
    public bool IsOn
    {
        get => Known.Contains(this) && _cell->IsOn != 0;
        set
        {
            if (!Known.Contains(this))
            {
                throw new InvalidOperationException("This hook was removed.");
            }

            Volatile.Write(ref _cell->IsOn, value ? 1 : 0);
        }
    }

    /// <summary>Hooks a function. It is on at once.</summary>
    /// <param name="function">The game's function, from <see cref="GameProgram.FindSymbol"/>.</param>
    /// <param name="replacement">The mod's: a <c>delegate* unmanaged</c> to a method with <c>[UnmanagedCallersOnly]</c>, that takes and returns the same, and lets no exception out.</param>
    /// <param name="parameters">How many parameters it has: the object counts for one, and the place of the result too when the game gives one.</param>
    /// <param name="result">What it returns.</param>
    /// <exception cref="EngineException">Its code cannot be hooked.</exception>
    public static NativeHook Install(nint function, nint replacement, int parameters, HookResult result)
    {
        NativeHook hook = Install(function, GameProgram.Current.FindEnd(function), replacement, parameters, result, $"The function at 0x{function:X}");
        hook.IsOn = true;
        return hook;
    }

    /// <summary>Takes it off. The game's own function is called again.</summary>
    public void Remove()
    {
        if (Known.Remove(this))
        {
            Free();
        }
    }

    /// <summary>Makes one that is off.</summary>
    /// <param name="function">The game's function.</param>
    /// <param name="end">Where the next one starts, 0 when it is not known.</param>
    /// <param name="replacement">The mod's.</param>
    /// <param name="parameters">How many parameters it has.</param>
    /// <param name="result">What it returns.</param>
    /// <param name="name">Its name, for what goes wrong.</param>
    internal static NativeHook Install(nint function, nint end, nint replacement, int parameters, HookResult result, string name)
    {
        ArgumentOutOfRangeException.ThrowIfZero(function);
        ArgumentOutOfRangeException.ThrowIfZero(replacement);
        ArgumentOutOfRangeException.ThrowIfNegative(parameters);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(parameters, 32);
        GameClass.CheckThread();

        // A script that is saved again finds the place it had, and keeps its turn among the mods.
        nint first = HookWriter.FindJump(function);
        for (HookCell* cell = first == 0 ? null : HookWriter.FindCell(first); cell is not null; cell = HookWriter.FindCell(cell->Next))
        {
            if (cell->Parameters == parameters && cell->Result == result && Interlocked.CompareExchange(ref cell->IsTaken, 1, 0) == 0)
            {
                cell->Replacement = replacement;
                return Keep(cell);
            }
        }

        bool isHooked = first != 0 && HookWriter.FindCell(first) is not null;
        nint next = isHooked ? first : HookWriter.Move(function, end == 0 ? function : end, name);
        (nint made, nint entry) = HookWriter.Write(function, next, replacement, parameters, result);
        NativeHook hook = Keep((HookCell*)made);
        HookWriter.Divert(function, entry);
        return hook;
    }

    private static NativeHook Keep(HookCell* cell)
    {
        var hook = new NativeHook(cell);
        Known.Add(hook);
        Undo.Note(typeof(NativeHook), RemoveAll);
        return hook;
    }

    private static void RemoveAll()
    {
        foreach (NativeHook hook in Known)
        {
            hook.Free();
        }

        Known.Clear();
    }

    private void Free()
    {
        Volatile.Write(ref _cell->IsOn, 0);
        Volatile.Write(ref _cell->IsTaken, 0);
    }
}
