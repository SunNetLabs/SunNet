using System.Runtime.InteropServices;

namespace SunNet.Engine.Machine;

/// <summary>Memory for code near the game's own: a short jump of the processor goes 2 GB far. It is never given back, the game may be running it.</summary>
internal static unsafe class CodeMemory
{
    private const int Size = 0x10000;
    private const int ReadWrite = 4;
    private const int ReadExecute = 0x20;
    private const int ReadWriteExecute = 0x40;
    private const long Reach = 0x7FF00000;

    // The code from the start, and what it reads from the end back: only that may be written as it runs.
    private const int DataSize = 0x4000;

    private static byte* _start;
    private static byte* _code;
    private static byte* _data;

    /// <summary>Where the code of the last place taken is counted from, for the system.</summary>
    public static nint Start => (nint)_start;

    /// <summary>Takes a place for code, and one for its data.</summary>
    /// <param name="near">What it has to be near of.</param>
    /// <param name="code">How many bytes of code.</param>
    /// <param name="data">How many bytes of data.</param>
    /// <exception cref="EngineException">There is none left near the game.</exception>
    public static (nint Code, nint Data) Take(nint near, int code, int data)
    {
        code = (code + 15) & ~15;
        data = (data + 15) & ~15;
        if (_start is null || _code + code > _start + Size - DataSize || _data - data < _start + Size - DataSize || !IsNear(near, (nint)_start) || !IsNear(near, (nint)_start + Size))
        {
            _start = Reserve(near);
            _code = _start;
            _data = _start + Size;
        }

        _data -= data;
        (nint, nint) place = ((nint)_code, (nint)_data);
        _code += code;
        return place;
    }

    /// <summary>Writes code where some is run already, or will be.</summary>
    public static void Write(nint at, ReadOnlySpan<byte> code)
    {
        uint before;
        if (VirtualProtect(at, (nuint)code.Length, ReadWriteExecute, &before) == 0)
        {
            throw new EngineException("The system does not let the mod change the game's code.");
        }

        if (code.Length == sizeof(long) && at % sizeof(long) == 0)
        {
            // In one go: another thread sees the old or the new one, never half of each.
            Volatile.Write(ref *(long*)at, MemoryMarshal.Read<long>(code));
        }
        else
        {
            code.CopyTo(new Span<byte>((void*)at, code.Length));
        }

        _ = VirtualProtect(at, (nuint)code.Length, before, &before);
        _ = FlushInstructionCache(-1, at, (nuint)code.Length);
    }

    public static bool IsNear(nint one, nint other) => Math.Abs((long)one - other) < Reach;

    /// <summary>Reads what may not be there.</summary>
    public static bool TryRead<T>(nint at, out T value)
        where T : unmanaged
    {
        fixed (T* to = &value)
        {
            nuint read;
            return ReadProcessMemory(-1, at, to, (nuint)sizeof(T), &read) != 0 && read == (nuint)sizeof(T);
        }
    }

    /// <summary>Tells the system how the stack is in the code, for the report of a crash.</summary>
    public static void Describe(nint function) => RtlAddFunctionTable(function, 1, Start);

    private static byte* Reserve(nint near)
    {
        // The nearest free place after the game, or before it.
        for (int side = 1; side >= -1; side -= 2)
        {
            nint at = near;
            while (at > Size && IsNear(near, at))
            {
                Region region;
                if (VirtualQuery(at, &region, (nuint)sizeof(Region)) == 0)
                {
                    break;
                }

                const int Free = 0x10000;
                nint first = (region.Start + Size - 1) & ~(Size - 1);
                nint last = ((region.Start + (nint)region.Length) & ~(Size - 1)) - Size;
                nint place = side > 0 ? first : last;
                if (region.State == Free && last >= first && place > 0 && IsNear(near, place) && VirtualAlloc(place, Size, 0x3000, ReadWrite) is not null and var found)
                {
                    uint before;
                    _ = VirtualProtect((nint)found, Size - DataSize, ReadExecute, &before);
                    return found;
                }

                at = side > 0 ? region.Start + (nint)region.Length : region.Start - 1;
            }
        }

        throw new EngineException("There is no memory left near the game's code for a hook.");
    }

    [DllImport("kernel32")]
    private static extern byte* VirtualAlloc(nint at, nuint size, uint kind, uint protection);

    [DllImport("kernel32")]
    private static extern int VirtualProtect(nint at, nuint size, uint protection, uint* before);

    [DllImport("kernel32")]
    private static extern nuint VirtualQuery(nint at, Region* region, nuint size);

    [DllImport("kernel32")]
    private static extern int FlushInstructionCache(nint process, nint at, nuint size);

    [DllImport("kernel32")]
    private static extern int ReadProcessMemory(nint process, nint at, void* to, nuint size, nuint* read);

    [DllImport("kernel32")]
    private static extern byte RtlAddFunctionTable(nint functions, uint count, nint start);

    [StructLayout(LayoutKind.Sequential)]
    private struct Region
    {
        public nint Start;
        public nint Reserved;
        public uint ReservedProtection;
        public uint Partition;
        public nuint Length;
        public uint State;
        public uint Protection;
        public uint Kind;
        private uint _end;
    }
}
