using System.ComponentModel;
using System.Globalization;
using SunNet.Engine.Symbols;

namespace SunNet.Engine;

/// <summary>What the generated code needs of a class, found by name in the game that runs. Mods have no use for it.</summary>
/// <remarks>
/// The lists come from the game the library was generated from: a field is "name type offset", a function its name for the linker. In
/// another build of the game the offsets and the addresses are others, and a few names are gone.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed unsafe class ClassLayout
{
    private readonly string _fieldList;
    private readonly string _functionList;
    private readonly string _slotList;
    private readonly int _knownSize;
    private int[]? _offsets;
    private nint[]? _functions;
    private int[]? _slots;
    private int _size;

    /// <summary>Notes what to find. Nothing is looked for before it is used.</summary>
    /// <param name="name">The class, as in C++.</param>
    /// <param name="symbol">Its name for the linker, or "" when it has none.</param>
    /// <param name="size">Its size where the library was generated.</param>
    /// <param name="fields">Its fields.</param>
    /// <param name="functions">Its functions and static variables.</param>
    /// <param name="slots">Its virtual functions.</param>
    public ClassLayout(string name, string symbol, int size, string fields, string functions, string slots)
    {
        Name = name;
        Symbol = symbol;
        _knownSize = size;
        _fieldList = fields;
        _functionList = functions;
        _slotList = slots;
    }

    /// <summary>The class, as in C++.</summary>
    public string Name { get; }

    /// <summary>Its name for the linker.</summary>
    public string Symbol { get; }

    /// <summary>The size of its objects in this game.</summary>
    public int Size => _size != 0 ? _size : _size = GameProgram.Current.GetClass(Name).Size;

    /// <summary>Where a field is, by its place in the list.</summary>
    /// <param name="index">Its place.</param>
    /// <exception cref="EngineException">The game has no such field.</exception>
    public int Offset(int index)
    {
        int offset = (_offsets ??= FindFields())[index];
        return offset >= 0 ? offset : throw new EngineException($"{Name}::{Entry(_fieldList, index).Split(' ')[0]} is not in this build of the game, or is not what it was: the mod needs an update.");
    }

    /// <summary>The address of a function or of a static variable, by its place in the list.</summary>
    /// <param name="index">Its place.</param>
    /// <exception cref="EngineException">The game has no such function.</exception>
    public nint Function(int index)
    {
        nint address = (_functions ??= FindFunctions())[index];
        return address != 0 ? address : throw new EngineException($"The function {Entry(_functionList, index)} is not in this build of the game: the mod needs an update.");
    }

    /// <summary>The place of a virtual function in the class's table, by its place in the list.</summary>
    /// <param name="index">Its place.</param>
    /// <exception cref="EngineException">The game has no such function.</exception>
    public int Slot(int index)
    {
        int slot = (_slots ??= FindSlots())[index];
        return slot >= 0 ? slot : throw new EngineException($"The virtual function {Entry(_slotList, index)} is not in this build of the game: the mod needs an update.");
    }

    /// <summary>Where another class it derives from is in it.</summary>
    /// <param name="name">That class.</param>
    /// <param name="known">Where it was in the game the library was generated from.</param>
    public int BaseOffset(string name, int known) => GameProgram.Current.GetClass(Name).Bases.Find(b => b.Name == name)?.Offset
        ?? throw new EngineException($"{Name} is no more a {name} in this build of the game (it was one at {known}): the mod needs an update.");

    /// <summary>What the game does not have as it was when the class was generated: for the tests.</summary>
    internal IEnumerable<string> FindMissing()
    {
        if (GameProgram.Current.GetClass(Name).Size != _knownSize)
        {
            yield return $"{Name}, of {_knownSize} bytes";
        }

        foreach ((string list, Func<bool[]> find) in new (string, Func<bool[]>)[]
        {
            (_fieldList, () => [.. FindFields().Select(o => o >= 0)]), (_functionList, () => [.. FindFunctions().Select(f => f != 0)]), (_slotList, () => [.. FindSlots().Select(s => s >= 0)]),
        })
        {
            if (list.Length > 0)
            {
                foreach ((int index, bool found) in find().Index())
                {
                    if (!found)
                    {
                        yield return $"{Name}: {Entry(list, index)}";
                    }
                }
            }
        }
    }

    private static string Entry(string list, int index) => list.Split('\n')[index];

    private int[] FindFields()
    {
        ClassModel model = GameProgram.Current.GetClass(Name);
        string[] list = _fieldList.Split('\n');
        int[] offsets = new int[list.Length];
        for (int i = 0; i < list.Length; i++)
        {
            string[] parts = list[i].Split(' ');
            int known = int.Parse(parts[^1], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            string shape = parts[1];
            FieldModel? field = model.Fields.Find(f => f.Name == parts[0]);

            // Those who decompile the game give names to its unknown fields as they understand them: the place is then still the same.
            field ??= model.Size == _knownSize ? model.Fields.Find(f => f.Offset == known) : null;
            offsets[i] = field is not null && TypeShape.Of(field) == shape ? field.Offset : -1;
        }

        return offsets;
    }

    private nint[] FindFunctions() => [.. _functionList.Split('\n').Select(GameProgram.Current.FindSymbol)];

    private int[] FindSlots()
    {
        ClassModel model = GameProgram.Current.GetClass(Name);
        return [.. _slotList.Split('\n').Select(s => model.Methods.Find(m => m.Symbol == s)?.Slot ?? -1)];
    }
}
