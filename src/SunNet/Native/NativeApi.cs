using System.Runtime.InteropServices;

namespace SunNet.Native;

/// <summary>The game's own tables of functions, for what the library has no easier way to do. Nothing here is checked.</summary>
public static unsafe class NativeApi
{
    private static SmsApi* _table;
    private static SmsApi* _known;
    private static SmsMod* _mod;
    private static int _thread;

    /// <summary>The tables. Only on the game's thread, from the mod's load on.</summary>
    /// <exception cref="InvalidOperationException">No game runs the mod, or this is another thread than the game's.</exception>
    public static SmsApi* Table
    {
        get
        {
            if (_table is null)
            {
                throw new InvalidOperationException("The game is not there yet: use it from OnLoad on.");
            }

            return Environment.CurrentManagedThreadId == _thread ? _table
                : throw new InvalidOperationException("The game can be used on its own thread only: use GameThread.Post.");
        }
    }

    /// <summary>The mod, as the functions of the tables take it.</summary>
    public static SmsMod* Mod => _mod;

    /// <summary>The same, under a name no type of the library has.</summary>
    internal static SmsMod* Self => _mod;

    internal static bool IsGameThread => _table is not null && Environment.CurrentManagedThreadId == _thread;

    internal static void Attach(SmsMod* mod, SmsApi* table)
    {
        _mod = mod;
        _table = Known(table);
        _thread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Checks that the game has something newer than API 1.8.</summary>
    /// <param name="table">The table it is in: null on a game without it.</param>
    /// <param name="function">Its place in the table, for a table that an older game has without it.</param>
    /// <exception cref="NotSupportedException">The game does not have it.</exception>
    internal static void Need(void* table, void* function = null)
    {
        // A table starts with its size.
        if (table is null || (function is not null && ((byte*)function - (byte*)table) + sizeof(nint) > *(uint*)table))
        {
            throw new NotSupportedException($"The game has mod API {Game.ApiVersion}, and this came later: update the game.");
        }
    }

    /// <summary>Writes to the game's log, from any thread.</summary>
    internal static void Log(LogLevel level, string message) => Log(_mod, level, message);

    /// <summary>The same, under the name of another mod: a script the mod runs.</summary>
    internal static void Log(SmsMod* mod, LogLevel level, string message)
    {
        SmsApi* table = _table;
        if (table is null)
        {
            Console.Error.WriteLine(message);
            return;
        }

        // The message is a printf format to the game.
        nint text = Marshal.StringToCoTaskMemUTF8(message.Replace("%", "%%", StringComparison.Ordinal));
        table->Core->Log(mod, (int)level, (byte*)text);
        Marshal.FreeCoTaskMem(text);
    }

    /// <summary>The game's list of tables as this library knows it: null for those an older game does not have.</summary>
    private static SmsApi* Known(SmsApi* game)
    {
        if (_known is null)
        {
            _known = (SmsApi*)NativeMemory.Alloc((nuint)sizeof(SmsApi));
        }

        NativeMemory.Clear(_known, (nuint)sizeof(SmsApi));
        NativeMemory.Copy(game, _known, Math.Min(game->Size, (nuint)sizeof(SmsApi)));

        // Some builds of the game have tables of their own in between: these are found by their magic number.
        _known->Parts = (SmsPartsApi*)Find(game, SmsConstants.PartsMagic);
        _known->Levels = (SmsLevelsApi*)Find(game, SmsConstants.LevelsMagic);
        _known->Bodies = (SmsBodiesApi*)Find(game, SmsConstants.BodiesMagic);
        return _known;
    }

    private static void* Find(SmsApi* game, uint magic)
    {
        var end = (uint**)((byte*)game + game->Size);
        for (uint** table = (uint**)&game->Models + 1; table < end; table++)
        {
            if (*table is not null && (*table)[1] == magic)
            {
                return *table;
            }
        }

        return null;
    }
}
