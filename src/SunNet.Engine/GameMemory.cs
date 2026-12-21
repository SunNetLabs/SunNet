using System.Runtime.InteropServices;
using SunNet.Native;

namespace SunNet.Engine;

/// <summary>The game's own memory. What a stage has taken of it is given back when the stage ends.</summary>
public static unsafe class GameMemory
{
    private const int Alignment = 16;

    /// <summary>Takes some, zeroed.</summary>
    /// <param name="size">How many bytes.</param>
    /// <exception cref="InvalidOperationException">The game has no more.</exception>
    public static nint Allocate(int size)
    {
        if (!NativeApi.IsGameThread)
        {
            throw new InvalidOperationException("The game can be used on its own thread only: use GameThread.Post.");
        }

        nint memory = ((delegate* unmanaged<uint, int, nint, nint>)Find("_ZN7JKRHeap5allocEjiPS_"))((uint)size, Alignment, 0);
        if (memory == 0)
        {
            throw new InvalidOperationException($"The game has no memory left for {size} bytes.");
        }

        NativeMemory.Clear((void*)memory, (nuint)size);
        return memory;
    }

    /// <summary>Gives some back, when nothing uses it any more.</summary>
    /// <param name="memory">Its address.</param>
    public static void Free(nint memory) => ((delegate* unmanaged<nint, nint, void>)Find("_ZN7JKRHeap4freeEPvPS_"))(memory, 0);

    private static nint Find(string symbol) => GameProgram.Current.FindSymbol(symbol) is not 0 and nint address ? address
        : throw new EngineException($"The function {symbol} is not in this build of the game.");
}
