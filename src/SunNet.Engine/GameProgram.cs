using System.Runtime.InteropServices;
using SunNet.Engine.Symbols;

namespace SunNet.Engine;

/// <summary>The game that runs, its classes and functions found by name in its own file.</summary>
/// <remarks>Each player builds the game: no address is the same for all. Reading them takes a fifth of a second, once.</remarks>
public sealed unsafe class GameProgram
{
    private static GameProgram? _current;

    private readonly ProgramModel _model;
    private readonly Dictionary<string, uint> _symbols;
    private readonly nint _base;
    private readonly Lazy<Dictionary<string, string>> _names;

    private GameProgram(string path, nint start)
    {
        using var image = new GameImage(path);
        _model = DwarfReader.Read(image, signatures: false);
        _symbols = new Dictionary<string, uint>(StringComparer.Ordinal);
        foreach ((string name, uint address) in image.ReadSymbols())
        {
            _ = _symbols.TryAdd(name, address);
        }

        _base = start;
        _names = new(() => _model.Classes.Values.Select(c => (Key: Mangling.Find(c), c.Name)).Where(c => c.Key is not null)
            .DistinctBy(c => c.Key).ToDictionary(c => c.Key!, c => c.Name, StringComparer.Ordinal));
    }

    /// <summary>The game the mod runs in.</summary>
    /// <exception cref="EngineException">Nothing can be found by name in it.</exception>
    public static GameProgram Current => _current ??= new GameProgram(
        Environment.ProcessPath ?? throw new EngineException("The game's file cannot be found."), NativeLibrary.GetMainProgramHandle());

    /// <summary>The address of a function or a variable of the game, or 0 when it has none of this name.</summary>
    /// <param name="symbol">Its name for the linker, as "_ZN6TMario8checkHotEv".</param>
    public nint FindSymbol(string symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);

        // The debug information names a constructor or a destructor once, and the linker has one for a whole object.
        return _symbols.TryGetValue(symbol, out uint address)
            || (symbol.Contains("C4E", StringComparison.Ordinal) && (_symbols.TryGetValue(symbol.Replace("C4E", "C1E", StringComparison.Ordinal), out address)
                || _symbols.TryGetValue(symbol.Replace("C4E", "C2E", StringComparison.Ordinal), out address)))
            || (symbol.Contains("D4E", StringComparison.Ordinal) && _symbols.TryGetValue(symbol.Replace("D4E", "D1E", StringComparison.Ordinal), out address))
            ? _base + (nint)address : 0;
    }

    /// <summary>For the tests, and tools outside of the game.</summary>
    internal static void Use(string path, nint start) => _current = new GameProgram(path, start);

    internal ClassModel GetClass(string name) => _model.Classes.TryGetValue(name, out ClassModel? found) ? found
        : throw new EngineException($"The class {name} is not in this build of the game: the mod needs an update.");

    /// <summary>The functions of a class's table, or 0 when the game has none for it.</summary>
    /// <param name="symbol">The name of the class for the linker.</param>
    internal nint FindTable(string symbol)
    {
        nint* table = (nint*)FindSymbol("_ZTV" + symbol);
        nint type = FindSymbol("_ZTI" + symbol);
        if (table is null || type == 0)
        {
            return 0;
        }

        // Its functions come after its description. Few things may be before that.
        const int Most = 32;
        for (int i = 1; i < Most; i++)
        {
            if (table[i] == type)
            {
                return (nint)(table + i + 1);
            }
        }

        return 0;
    }

    /// <summary>The place in a class's table of the destructor that gives the memory back too, or -1. Only the table itself tells it.</summary>
    /// <param name="symbol">The name of the class for the linker.</param>
    internal int FindDestructor(string symbol)
    {
        nint* table = (nint*)FindTable(symbol);
        nint destructor = FindSymbol(symbol.StartsWith('N') ? $"_Z{symbol[..^1]}D0Ev" : $"_ZN{symbol}D0Ev");
        if (table is null || destructor == 0)
        {
            return -1;
        }

        var slots = new ReadOnlySpan<nint>(table, (int)((FindEnd((nint)table) - (nint)table) / sizeof(nint)));
        return slots.IndexOf(destructor);
    }

    /// <summary>Where what has an address in it starts. 0 when it is not the game's.</summary>
    internal nint FindStart(nint inside)
    {
        if (inside < _base || inside - _base > _symbols.Values.Max())
        {
            return 0;
        }

        uint at = (uint)(inside - _base);
        return _base + (nint)_symbols.Values.Where(a => a <= at).Max();
    }

    /// <summary>Where what is at an address ends: at the next thing the linker knows. 0 when it is not the game's.</summary>
    internal nint FindEnd(nint start)
    {
        if (start < _base || start - _base > _symbols.Values.Max())
        {
            return 0;
        }

        uint from = (uint)(start - _base), next = uint.MaxValue;
        foreach (uint address in _symbols.Values)
        {
            next = address > from && address < next ? address : next;
        }

        return _base + (nint)next;
    }

    /// <summary>How many virtual functions a class has, with those of the classes it derives from. Destructors that come last are not in it.</summary>
    internal int CountSlots(string name)
    {
        ClassModel model = GetClass(name);
        int own = model.Methods.Count == 0 ? 0 : model.Methods.Max(m => m.Slot + 1);
        return model.Bases.Find(b => b.Offset == 0) is { } primary ? Math.Max(own, CountSlots(primary.Name)) : own;
    }

    /// <summary>A class by the name its objects carry, or that name when the debug information does not have it.</summary>
    internal string NameOf(string symbol) => _names.Value.GetValueOrDefault(symbol, symbol);
}
