using System.Collections.Frozen;
using System.Runtime.InteropServices;
using SunNet.Hosting;

namespace SunNet.Engine;

/// <summary>A change to the game at the address where a mod for the GameCube makes it. <see cref="GameCubeHookAttribute"/> is the easy way to have a method called.</summary>
/// <remarks>
/// The port asks at some addresses only: those that Super Mario Eclipse and the mods it is made of change. <see cref="IsReached"/> tells whether it did.
/// When several mods change one address, the last that came is the only one that counts.
/// </remarks>
public sealed unsafe class GameCubePatch
{
    private const int Registers = 32;

    private static readonly List<GameCubePatch> Known = [];

    // Read by other threads of the game too: replaced as a whole, never changed.
    private static FrozenDictionary<uint, GameCubePatch> _calls = FrozenDictionary<uint, GameCubePatch>.Empty;
    private static FrozenDictionary<uint, GameCubePatch> _words = FrozenDictionary<uint, GameCubePatch>.Empty;
    private static NativeHook? _onCall;
    private static NativeHook? _onWord;
    private static uint* _generation;
    private static nint* _registers;

    private readonly bool _isWord;
    private readonly nint _value;
    private volatile bool _isReached;
    private bool _isOn;

    private GameCubePatch(uint address, bool isWord, nint value) => (Address, _isWord, _value) = (address, isWord, value);

    /// <summary>The address, in the American game.</summary>
    public uint Address { get; }

    /// <summary>The game has come there since, and asked. When it stays false, the port may have no such place.</summary>
    public bool IsReached => _isReached;

    /// <summary>It counts. False lets the game's own code through.</summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            GameClass.CheckThread();
            if (!Known.Contains(this))
            {
                throw new InvalidOperationException("This patch was removed.");
            }

            if (_isOn != value)
            {
                _isOn = value;
                Update();
            }
        }
    }

    /// <summary>Has the game call a function of the mod there: SMS_PATCH_BL and SMS_PATCH_B in a mod for the GameCube.</summary>
    /// <param name="address">The address of the instruction, in the American game.</param>
    /// <param name="function">A <c>delegate* unmanaged</c> to a method with <c>[UnmanagedCallersOnly]</c> that takes and returns what the port has there, and lets no exception out.</param>
    /// <exception cref="EngineException">This build of the game cannot be changed this way.</exception>
    public static GameCubePatch Call(uint address, nint function)
    {
        ArgumentOutOfRangeException.ThrowIfZero(function);
        return Add(new GameCubePatch(address, isWord: false, function));
    }

    /// <summary>Puts a word in place of an instruction: SMS_WRITE_32 and PowerPC::writeU32 in a mod for the GameCube.</summary>
    /// <param name="address">Its address, in the American game.</param>
    /// <param name="value">The word: 0x60000000 is an instruction that does nothing.</param>
    /// <exception cref="EngineException">This build of the game cannot be changed this way.</exception>
    public static GameCubePatch Word(uint address, uint value) => Add(new GameCubePatch(address, isWord: true, (nint)value));

    /// <summary>What a register of the GameCube would hold, for the function that the game calls now.</summary>
    /// <param name="number">The register: 30 is r30.</param>
    public static nint Register(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(number, Registers);
        return _registers is null ? 0 : _registers[number];
    }

    /// <summary>Takes it off.</summary>
    public void Remove()
    {
        GameClass.CheckThread();
        if (Known.Remove(this))
        {
            _isOn = false;
            Update();
        }
    }

    private static GameCubePatch Add(GameCubePatch patch)
    {
        GameClass.CheckThread();
        if (Known.Count == 0)
        {
            Listen();
        }

        Known.Add(patch);
        patch._isOn = true;
        Update();
        return patch;
    }

    /// <summary>The game has a list of its own, that it reads only when it was built with such mods. Two functions of it answer: they are hooked.</summary>
    private static void Listen()
    {
        _generation = (uint*)Find("sms_mod_generation");
        _registers = (nint*)Find("sms_mod_gpr");
        nint call = Find("sms_mod_target"), word = Find("sms_mod_word");
        _onCall ??= NativeHook.Install(call, (nint)(delegate* unmanaged<uint, nint>)&OnCall, 1, HookResult.Integer);
        _onWord ??= NativeHook.Install(word, (nint)(delegate* unmanaged<uint, uint*, int>)&OnWord, 2, HookResult.Integer);

        Undo.Note(typeof(GameCubePatch), RemoveAll);
    }

    private static nint Find(string symbol) => GameProgram.Current.FindSymbol(symbol) is not 0 and nint address ? address
        : throw new EngineException($"This build of the game has no {symbol}: it cannot be changed where mods for the GameCube change it.");

    private static void RemoveAll()
    {
        Known.Clear();
        Update();
        (_onCall, _onWord) = (null, null);
    }

    private static void Update()
    {
        _calls = Known.Where(p => p is { _isWord: false, _isOn: true }).GroupBy(p => p.Address).ToFrozenDictionary(g => g.Key, g => g.Last());
        _words = Known.Where(p => p is { _isWord: true, _isOn: true }).GroupBy(p => p.Address).ToFrozenDictionary(g => g.Key, g => g.Last());

        // The game keeps the answers until this changes.
        _ = Interlocked.Increment(ref *_generation);
    }

    [UnmanagedCallersOnly]
    private static nint OnCall(uint address)
    {
        if (_calls.TryGetValue(address, out GameCubePatch? patch))
        {
            patch._isReached = true;
            return patch._value;
        }

        return _onCall is { } hook ? ((delegate* unmanaged<uint, nint>)hook.Original)(address) : 0;
    }

    [UnmanagedCallersOnly]
    private static int OnWord(uint address, uint* value)
    {
        if (_words.TryGetValue(address, out GameCubePatch? patch))
        {
            patch._isReached = true;
            *value = (uint)patch._value;
            return 1;
        }

        return _onWord is { } hook ? ((delegate* unmanaged<uint, uint*, int>)hook.Original)(address, value) : 0;
    }
}
