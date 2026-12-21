using System.Runtime.InteropServices;

namespace SunNet.Engine;

/// <summary>The table of virtual functions of a class of the mod's: the game's, with the overrides in it.</summary>
/// <remarks>It is never freed: the game may still have an object with it.</remarks>
internal sealed unsafe class VirtualTable
{
    private static readonly Dictionary<(Type Type, nint Game), VirtualTable> Known = [];

    private readonly HashSet<string> _overrides;
    private readonly ClassLayout _layout;
    private readonly nint _start;

    // What comes before the functions: how far the whole object is, its class, and before them where its virtual bases are.
    private readonly int _header = 2;
    private readonly nint _end;
    private readonly nint* _own;
    private readonly nint* _original;

    private VirtualTable(GameClass first, nint game)
    {
        _layout = first.Layout;
        _overrides = Overrides.Of(first.GetType());
        nint pure = GameProgram.Current.FindSymbol("__cxa_pure_virtual");
        delegate* unmanaged<nint> missing = &Missing;
        if (game == 0)
        {
            // The compiler left out the table of a class that is always derived from. Two destructors may come last.
            int count = GameProgram.Current.CountSlots(_layout.Name) + _header + 2;
            _original = (nint*)NativeMemory.AllocZeroed((nuint)count, (nuint)sizeof(nint));
            new Span<nint>(_original + _header, count - _header).Fill((nint)missing);
            _start = (nint)_original;
            _end = _start + (count * sizeof(nint));
        }
        else
        {
            // The tables of the other classes it derives from follow its own. Nothing tells the end of one that another mod made.
            _header = GameProgram.Current.FindStart(game) is not 0 and nint named ? (int)((game - named) / sizeof(nint)) : _header;
            _start = game - (_header * sizeof(nint));
            _end = GameProgram.Current.FindEnd(_start) is not 0 and nint end ? end : game + (GameProgram.Current.CountSlots(_layout.Name) * sizeof(nint));
            _original = (nint*)NativeMemory.Alloc((nuint)(_end - _start));
            new Span<byte>((void*)_start, (int)(_end - _start)).CopyTo(new Span<byte>(_original, (int)(_end - _start)));
        }

        IsWhole = true;
        int length = (int)(_end - _start) / sizeof(nint);
        for (int i = 0; i < length; i++)
        {
            if (_original[i] == (nint)missing || (pure != 0 && _original[i] == pure))
            {
                _original[i] = (nint)missing;
                IsWhole = false;
            }
        }

        _own = (nint*)NativeMemory.Alloc((nuint)length, (nuint)sizeof(nint));
        new Span<nint>(_original, length).CopyTo(new Span<nint>(_own, length));
        first.Patch(this);
    }

    /// <summary>What the objects of the mod's class point to.</summary>
    public nint Address => (nint)(_own + _header);

    /// <summary>The game's functions, before the overrides.</summary>
    public nint* Game => _original + _header;

    /// <summary>The game has every function of it.</summary>
    private bool IsWhole { get; }

    public static VirtualTable For(GameClass own)
    {
        nint game = *(nint*)own.Pointer;
        if (!Known.TryGetValue((own.GetType(), game), out VirtualTable? table))
        {
            table = new VirtualTable(own, game);
            Known[(own.GetType(), game)] = table;
        }

        return table;
    }

    /// <summary>Puts a function in its place, when the mod's class overrides it.</summary>
    /// <param name="name">The function's name.</param>
    /// <param name="slot">Its place.</param>
    /// <param name="function">What the game calls, that calls the override.</param>
    public void Set(string name, int slot, nint function)
    {
        if (_overrides.Contains(name))
        {
            _own[slot + _header] = function;
        }
    }

    /// <summary>Gives the table to an object.</summary>
    public void Install(nint self, int size)
    {
        *(nint*)self = *(nint*)self == 0 ? Address : *(nint*)self;
        Move(self, size, _start, _end, (nint)_own);
    }

    /// <summary>Gives the game's own table back to an object. One of a class the game never makes as it is stays, and does nothing.</summary>
    public void Release(nint self, int size)
    {
        if (IsWhole)
        {
            Move(self, size, (nint)_own, (nint)_own + (_end - _start), _start);
        }
    }

    /// <summary>The mod goes: nothing of the game's calls its functions any more, and coming back it starts again.</summary>
    public static void ForgetAll()
    {
        foreach (VirtualTable table in Known.Values)
        {
            int length = (int)(table._end - table._start) / sizeof(nint);
            for (int i = 0; i < length; i++)
            {
                if (table._own[i] != table._original[i] || table._own[i] == (nint)(delegate* unmanaged<nint>)&Missing)
                {
                    table._own[i] = (nint)(delegate* unmanaged<nint>)&Nothing;
                }
            }
        }

        Known.Clear();
    }

    private static void Move(nint self, int size, nint start, nint end, nint to)
    {
        // One for the class, and one for each other class with virtual functions it derives from.
        for (int i = 0; i + sizeof(nint) <= size; i += sizeof(nint))
        {
            nint* place = (nint*)(self + i);
            if (*place > start && *place < end)
            {
                *place = *place - start + to;
            }
        }
    }

    [UnmanagedCallersOnly]
    private static nint Nothing() => 0;

    [UnmanagedCallersOnly]
    private static nint Missing()
    {
        Log.Error("The game called a function its own class leaves out, and the mod's class does not override it.");
        return 0;
    }
}
