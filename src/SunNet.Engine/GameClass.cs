using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Engine.Symbols;
using SunNet.Native;

namespace SunNet.Engine;

/// <summary>An object of the game, of any of its classes.</summary>
/// <remarks>
/// <para>What the game has made is good until the stage changes: do not keep it past that.</para>
/// <para>A class of a mod that derives from one of the game's is one to the game too: <c>new</c> makes its object in the game's memory, and
/// what it overrides runs in place of the game's own function.</para>
/// </remarks>
public abstract unsafe class GameClass : IEquatable<GameClass>
{
    private static readonly Dictionary<nint, GameClass> Owned = [];
    private static readonly HashSet<string> Told = [];
    private static readonly byte* Kept = (byte*)NativeMemory.AllocZeroed(16 * 64);
    private static int _kept;
    private static int _mostOwned = 64;

    private byte[]? _memory;
    private VirtualTable? _table;
    private bool _isMade;

    /// <summary>Uses an object that is there, or makes the ground for one when the pointer is null.</summary>
    /// <param name="at">Where it is.</param>
    protected GameClass(GamePointer at)
    {
        Pointer = at.Address;
        if (Pointer != 0 && IsOfMod)
        {
            Own();
        }
    }

    /// <summary>Its address.</summary>
    public nint Pointer { get; private set; }

    /// <summary>The class it really is, as in C++. For an object without virtual functions, the class it is used as.</summary>
    public string ClassName
    {
        get
        {
            byte* type = FindType();
            return type is null ? Layout.Name : GameProgram.Current.NameOf(TypeName(type));
        }
    }

    /// <summary>The layout of the game's class it is, or derives from.</summary>
    internal abstract ClassLayout Layout { get; }

    /// <summary>It is of a class of the mod's: the generated ones are all in this library.</summary>
    private bool IsOfMod => GetType().Assembly != typeof(GameClass).Assembly;

    /// <summary>The game's memory still has it, and not something else in its place.</summary>
    private bool IsThere => _table is not null && *(nint*)Pointer == _table.Address;

    /// <summary>The same object of the game.</summary>
    /// <param name="left">An object.</param>
    /// <param name="right">Another.</param>
    public static bool operator ==(GameClass? left, GameClass? right) => (left?.Pointer ?? 0) == (right?.Pointer ?? 0);

    /// <summary>Two objects of the game.</summary>
    /// <param name="left">An object.</param>
    /// <param name="right">Another.</param>
    public static bool operator !=(GameClass? left, GameClass? right) => !(left == right);

    /// <summary>The object at an address, or null for the address 0. It is not checked to be one.</summary>
    /// <typeparam name="T">Its class.</typeparam>
    /// <param name="address">The address.</param>
    public static T? At<T>(nint address)
        where T : GameClass, IGameClass<T>
    {
        // A mod's own comes back as itself.
        return address == 0 ? null
            : Owned.TryGetValue(address, out GameClass? own) && own is T known && own.IsThere ? known : T.From(new GamePointer(address));
    }

    /// <summary>The object as one of another class, or null when it is none: the game says what it really is.</summary>
    /// <typeparam name="T">The class.</typeparam>
    public T? As<T>()
        where T : GameClass, IGameClass<T>
    {
        if (this is T already)
        {
            return already;
        }

        // Before what the object is, its table says how far the whole of it starts: this may be the part of another class in it.
        byte* type = FindType();
        return type is null || Cast(type, Pointer + (*(nint**)Pointer)[-2], T.LayoutOf.Symbol) is not (nint address and not 0) ? null : At<T>(address);
    }

    /// <summary>Has the game destroy it, and gives its memory back. For what the mod made, when nothing in the game has it any more.</summary>
    /// <exception cref="InvalidOperationException">Its class has no virtual destructor.</exception>
    public void Destroy()
    {
        int slot = -1;
        for (ClassModel? model = GameProgram.Current.GetClass(Layout.Name); model is not null && slot < 0; model = BaseOf(model))
        {
            slot = Mangling.Find(model) is { } symbol ? GameProgram.Current.FindDestructor(symbol) : -1;
        }

        if (slot < 0)
        {
            throw new InvalidOperationException($"{Layout.Name} has no virtual destructor: free its memory with GameMemory.");
        }

        ((delegate* unmanaged<nint, void>)VirtualFunction(slot))(Check());
        _ = Owned.Remove(Pointer);
        Pointer = 0;
    }

    /// <summary>Its fields and what is in them, a line each, those of the classes it derives from first. To look at it in the log.</summary>
    public string Dump() => FieldDump.Write(Check(), Layout.Name);

    /// <inheritdoc/>
    public bool Equals(GameClass? other) => this == other;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is GameClass other && this == other;

    /// <inheritdoc/>
    public override int GetHashCode() => Pointer.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Pointer == 0 ? $"{Layout.Name} (gone)" : $"{ClassName} at 0x{Pointer:X}";

    /// <summary>Puts the functions the mod's class overrides in place of the game's.</summary>
    internal virtual void Patch(VirtualTable table)
    {
    }

    /// <summary>Memory for an object, zeroed: the game's constructor comes next.</summary>
    private protected nint Allocate()
    {
        Pointer = GameMemory.Allocate(Layout.Size);
        return Pointer;
    }

    /// <summary>The game's constructor is done. Its class has its own table then: the mod's comes in its place.</summary>
    private protected void Made()
    {
        if (IsOfMod)
        {
            _isMade = true;
            Own();
        }
    }

    /// <summary>Has no constructor that can be called: the object is its zeroed memory, with its functions.</summary>
    private protected void AllocateBare()
    {
        nint* self = (nint*)Allocate();
        *self = Layout.Symbol.Length > 0 ? GameProgram.Current.FindTable(Layout.Symbol) : 0;
        Made();
    }

    /// <summary>Memory for a value a function returns: it goes with the object.</summary>
    internal nint AllocateValue()
    {
        _memory = GC.AllocateArray<byte>(Math.Max(Layout.Size, sizeof(long)), pinned: true);
        Pointer = (nint)Unsafe.AsPointer(ref _memory[0]);
        return Pointer;
    }

    /// <summary>A field.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte* Field(int offset) => (byte*)Check() + offset;

    /// <summary>Its address, when it may be used.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal nint Check()
    {
        if (Pointer == 0 || !NativeApi.IsGameThread)
        {
            Refuse();
        }

        return Pointer;
    }

    /// <summary>The function in a place of its table: the game's own for a class of the mod's, whose override calls it as its base.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal nint VirtualFunction(int slot) => (_table is null ? *(nint**)Check() : _table.Game)[slot];

    /// <summary>The address of an object, or 0 for null.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint To(GameClass? of) => of is null ? 0 : of.Check();

    /// <summary>A static variable.</summary>
    internal static byte* StaticField(nint address)
    {
        CheckThread();
        return (byte*)address;
    }

    internal static void CheckThread()
    {
        if (!NativeApi.IsGameThread)
        {
            throw new InvalidOperationException("The game can be used on its own thread only: use GameThread.Post.");
        }
    }

    /// <summary>An object without a place yet, for a value a function returns.</summary>
    internal static T Blank<T>()
        where T : GameClass, IGameClass<T> => T.From(default);

    /// <summary>A copy of a value.</summary>
    internal static T Copy<T>(nint from)
        where T : GameClass, IGameClass<T>
    {
        T copy = Blank<T>();
        nint to = copy.AllocateValue();
        new Span<byte>((void*)from, copy.Layout.Size).CopyTo(new Span<byte>((void*)to, copy.Layout.Size));
        return copy;
    }

    internal void CopyTo(byte* to) => new Span<byte>((void*)Check(), Layout.Size).CopyTo(new Span<byte>(to, Layout.Size));

    /// <summary>A place for a value that an override returns by its address: good for the next few.</summary>
    internal static nint Keep<T>(T value)
        where T : unmanaged
    {
        const int Room = 64;
        _kept = (_kept + 1) % 16;
        byte* place = Kept + (_kept * Room);
        *(T*)place = value;
        return (nint)place;
    }

    /// <summary>The object of the mod's class the game calls.</summary>
    internal static T Called<T>(nint self)
        where T : GameClass
    {
        GameThread.Enter();
        return (T)Owned[self];
    }

    /// <summary>What the mod's function throws stays in the log, once: the game calls most of them several times a tick.</summary>
    internal static void Failed(nint self, string function, Exception e)
    {
        string name = $"{(Owned.TryGetValue(self, out GameClass? own) ? own.GetType().Name : "An object")}.{function}";
        if (Told.Add($"{name} {e.GetType().Name}"))
        {
            Log.Error($"{name} failed. It is not told again if it does", e);
        }
    }

    /// <summary>The stage has it for good: it stays there when the mod goes, as the game's own.</summary>
    internal void GiveAway() => _isMade = false;

    /// <summary>The mod goes. What it made leaves the stage, and what was there before it is the game's own again.</summary>
    private static void Release()
    {
        foreach (GameClass own in Owned.Values.Where(o => o.IsThere).ToArray())
        {
            if (own._isMade && own is JDrama.TViewObj made)
            {
                _ = Scene.Remove(made);
            }

            if (own.IsThere)
            {
                own._table!.Release(own.Pointer, own.Layout.Size);
            }
        }

        Owned.Clear();
        VirtualTable.ForgetAll();
    }

    private static ClassModel? BaseOf(ClassModel model) =>
        model.Bases.Find(b => b.Offset == 0) is { } primary ? GameProgram.Current.GetClass(primary.Name) : null;

    /// <summary>The compiler's description of a class is a table, a name, and its bases.</summary>
    private static string TypeName(byte* type) => Marshal.PtrToStringUTF8((nint)(*(byte**)(type + 8)))!.TrimStart('*');

    /// <summary>Where the object of a class is in one of a class that derives from it, or 0.</summary>
    private static nint Cast(byte* type, nint address, string symbol)
    {
        if (TypeName(type) == symbol)
        {
            return address;
        }

        // __class_type_info has no base, __si_class_type_info one at the same place, __vmi_class_type_info several.
        string kind = TypeName((*(byte***)type)[-1]);
        if (kind.Contains("__si_class", StringComparison.Ordinal))
        {
            return Cast(*(byte**)(type + 16), address, symbol);
        }

        if (kind.Contains("__vmi_class", StringComparison.Ordinal))
        {
            int count = *(int*)(type + 20);
            for (int i = 0; i < count; i++)
            {
                // On Windows the flags take the low byte of 64 bits. Where a virtual base is, the object's table says.
                byte* inner = type + 24 + (i * 16);
                long flags = *(long*)(inner + 8), offset = flags >> 8;
                offset = (flags & 1) == 0 ? offset : *(nint*)(*(nint*)address + (nint)offset);
                if (Cast(*(byte**)inner, address + (nint)offset, symbol) is not 0 and nint found)
                {
                    return found;
                }
            }
        }

        return 0;
    }

    private byte* FindType()
    {
        nint start = Check();
        ClassModel? model = GameProgram.Current.GetClass(Layout.Name);
        while (model is not null && !model.Methods.Exists(m => m.Slot >= 0))
        {
            model = BaseOf(model);
        }

        // Without virtual functions the object does not say what it is.
        return model is null || *(byte***)start is null ? null : (*(byte***)start)[-1];
    }

    private void Own()
    {
        if (Owned.Count >= _mostOwned)
        {
            foreach (nint gone in Owned.Where(o => !o.Value.IsThere).Select(o => o.Key).ToArray())
            {
                _ = Owned.Remove(gone);
            }

            _mostOwned = Math.Max(64, Owned.Count * 2);
        }

        Hosting.Undo.Note(typeof(GameClass), Release);
        if (Owned.TryGetValue(Check(), out GameClass? before) && before.IsThere)
        {
            before._table!.Release(Pointer, before.Layout.Size);
        }

        Owned[Pointer] = this;
        _table = VirtualTable.For(this);
        _table.Install(Pointer, Layout.Size);
    }

    private void Refuse() => throw (Pointer == 0
        ? new InvalidOperationException($"This {Layout.Name} is no more in the game.")
        : new InvalidOperationException("The game can be used on its own thread only: use GameThread.Post."));
}
