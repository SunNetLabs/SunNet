using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace SunNet.Engine.Machine;

/// <summary>Writes the code of a hook.</summary>
/// <remarks>
/// The game's compiler knows which registers a function leaves alone, and its callers count on them: past what the platform asks for. So the code
/// around the mod's function gives every register back, but the one of the result.
/// </remarks>
internal static unsafe class HookWriter
{
    /// <summary>The bytes of the jump that goes at the start of the game's function.</summary>
    public const int JumpSize = 5;

    private const int MostCode = 512;

    /// <summary>Makes a hook that nothing calls yet.</summary>
    /// <param name="near">The game's function.</param>
    /// <param name="next">What it calls when it is off.</param>
    /// <param name="replacement">The mod's function.</param>
    /// <param name="parameters">How many parameters it has, with the object, and the place of the result when there is one.</param>
    /// <param name="result">What it returns.</param>
    /// <returns>Its cell, and what the game is to call.</returns>
    public static (nint Cell, nint Entry) Write(nint near, nint next, nint replacement, int parameters, HookResult result)
    {
        (nint place, nint data) = CodeMemory.Take(near, MostCode, sizeof(HookCell));
        var cell = (HookCell*)data;
        *cell = new HookCell { IsTaken = 1, Replacement = replacement, Next = next, Parameters = parameters, Result = result };

        var code = new List<byte>(MostCode);
        code.AddRange(BitConverter.GetBytes(HookCell.Mark));
        code.AddRange(BitConverter.GetBytes((long)data));
        nint At() => place + code.Count;
        void Emit(params ReadOnlySpan<byte> bytes) => code.AddRange(bytes);
        void Number(int value) => code.AddRange(BitConverter.GetBytes(value));
        int entry = code.Count;

        // cmp dword [cell.IsOn], 0; jne on; jmp [cell.Next]
        Emit(0x83, 0x3D);
        Number((int)((nint)(&cell->IsOn) - (At() + 5)));
        Emit(0, 0x75, 6, 0xFF, 0x25);
        Number((int)((nint)(&cell->Next) - (At() + 4)));

        // push rbp; mov rbp, rsp; sub rsp, frame. The place for four parameters, the others, and the registers.
        int stacked = Math.Max(parameters - 4, 0);
        const int Integers = 7 * 8, Floats = 6 * 16;
        int saved = Integers + 8 + Floats, frame = (32 + (stacked * 8) + saved + 15) & ~15;
        int body = code.Count;
        Emit(0x55, 0x48, 0x89, 0xE5, 0x48, 0x81, 0xEC);
        Number(frame);
        int prologue = code.Count - body;

        // rax, rcx, rdx, r8, r9, r10, r11: each at [rbp - 8 * (its place + 1)].
        ReadOnlySpan<byte> registers = [0, 1, 2, 8, 9, 10, 11];
        for (int i = 0; i < registers.Length; i++)
        {
            Emit((byte)(registers[i] > 7 ? 0x4C : 0x48), 0x89, (byte)(0x45 | ((registers[i] & 7) << 3)), (byte)(-8 * (i + 1)));
        }

        // movaps [rbp - saved + 16 * i], xmm0 to 5
        for (int i = 0; i < 6; i++)
        {
            Emit(0x0F, 0x29, (byte)(0x85 | (i << 3)));
            Number((16 * i) - saved);
        }

        // The parameters that are on the stack: past the frame, the way back and the place of the first four.
        for (int i = 0; i < stacked; i++)
        {
            Emit(0x48, 0x8B, 0x85);
            Number(16 + 32 + (8 * i));
            Emit(0x48, 0x89, 0x84, 0x24);
            Number(32 + (8 * i));
        }

        Emit(0xFF, 0x15);
        Number((int)((nint)(&cell->Replacement) - (At() + 4)));
        for (int i = result == HookResult.Integer ? 1 : 0; i < registers.Length; i++)
        {
            Emit((byte)(registers[i] > 7 ? 0x4C : 0x48), 0x8B, (byte)(0x45 | ((registers[i] & 7) << 3)), (byte)(-8 * (i + 1)));
        }

        for (int i = result == HookResult.Float ? 1 : 0; i < 6; i++)
        {
            Emit(0x0F, 0x28, (byte)(0x85 | (i << 3)));
            Number((16 * i) - saved);
        }

        // mov rsp, rbp; pop rbp; ret
        Emit(0x48, 0x89, 0xEC, 0x5D, 0xC3);
        int end = code.Count;

        // How the stack is, as the system wants it told: the frame, rbp as it is set, rbp as it is kept. Then where the code is.
        while (code.Count % 4 != 0)
        {
            code.Add(0xCC);
        }

        int described = code.Count, start = (int)(place - CodeMemory.Start);
        Emit(1, (byte)prologue, 4, 5, (byte)prologue, 1);
        code.AddRange(BitConverter.GetBytes((ushort)(frame / 8)));
        Emit(4, 3, 1, 0x50);
        int table = code.Count;
        Number(start + body);
        Number(start + end);
        Number(start + described);
        CodeMemory.Write(place, CollectionsMarshal.AsSpan(code));
        CodeMemory.Describe(place + table);
        return (data, place + entry);
    }

    /// <summary>Copies the start of a function, that a jump comes in place of, with a jump to the rest of it.</summary>
    /// <param name="function">The game's function.</param>
    /// <param name="end">Where the next one starts.</param>
    /// <param name="name">Its name, for what goes wrong.</param>
    /// <exception cref="EngineException">Its start cannot be moved.</exception>
    public static nint Move(nint function, nint end, string name)
    {
        var from = (byte*)function;
        int length = 0;
        bool isOver = false;
        var starts = new List<(int At, Instruction Read)>();
        while (length < JumpSize)
        {
            Instruction read = Instruction.Read(from + length);

            // After the end of a small function there may be nothing but what fills up to the next one.
            if (read.Length == 0 || (isOver && !IsFiller(from + length)) || (read.IsBranch && read.RelativeSize == 1 && from[length] is >= 0xE0 and <= 0xE3))
            {
                throw new EngineException($"{name} cannot be hooked: its code starts in a way that SunNet does not know.");
            }

            if (!isOver)
            {
                starts.Add((length, read));
            }

            length += read.Length;
            isOver |= read.IsEnd;
        }

        // A loop back to what the jump covers would land in the middle of it.
        for (byte* at = from; at < (byte*)end;)
        {
            Instruction read = Instruction.Read(at);
            if (read.Length == 0)
            {
                break;
            }

            if (read.IsBranch && Target(at, read) is { } to && to > function && to < function + length)
            {
                throw new EngineException($"{name} cannot be hooked: it goes back to its own start.");
            }

            at += read.Length;
        }

        // A short jump becomes a long one: at most 6 bytes for each.
        (nint place, _) = CodeMemory.Take(function, length + (starts.Count * 6) + 14, 0);
        var code = new List<byte>();
        foreach ((int at, Instruction read) in starts)
        {
            byte* own = from + at;
            var bytes = new Span<byte>(own, read.Length);
            if (read.Relative == 0)
            {
                code.AddRange(bytes);
                continue;
            }

            nint target = Target(own, read);
            if (read.IsBranch && read.RelativeSize == 1)
            {
                code.AddRange(*own == 0xEB ? [0xE9] : [0x0F, (byte)(*own + 0x10)]);
                code.AddRange(BitConverter.GetBytes(checked((int)(target - (place + code.Count + 4)))));
                continue;
            }

            int start = code.Count;
            code.AddRange(bytes);
            BinaryPrimitives.WriteInt32LittleEndian(CollectionsMarshal.AsSpan(code)[(start + read.Relative)..], checked((int)(target - (place + start + read.Length))));
        }

        if (!isOver)
        {
            code.Add(0xE9);
            code.AddRange(BitConverter.GetBytes(checked((int)(function + length - (place + code.Count + 4)))));
        }

        CodeMemory.Write(place, CollectionsMarshal.AsSpan(code));
        return place;
    }

    /// <summary>Makes a function start with a jump.</summary>
    public static void Divert(nint function, nint to)
    {
        // The three bytes after it stay as they are: with them it is written in one go.
        Span<byte> start = stackalloc byte[sizeof(long)];
        new Span<byte>((void*)function, start.Length).CopyTo(start);
        start[0] = 0xE9;
        BinaryPrimitives.WriteInt32LittleEndian(start[1..], checked((int)(to - (function + JumpSize))));
        CodeMemory.Write(function, start);
    }

    /// <summary>The cell of the hook at an address, or null when there is none.</summary>
    public static HookCell* FindCell(nint entry) =>
        CodeMemory.TryRead(entry - 16, out long mark) && mark == HookCell.Mark && CodeMemory.TryRead(entry - 8, out long cell) ? (HookCell*)cell : null;

    /// <summary>Where the jump at the start of a function goes, or 0 when it starts with none.</summary>
    public static nint FindJump(nint function) => *(byte*)function == 0xE9 ? function + JumpSize + *(int*)(function + 1) : 0;

    private static nint Target(byte* at, Instruction read) =>
        (nint)at + read.Length + (read.RelativeSize == 1 ? *(sbyte*)(at + read.Relative) : *(int*)(at + read.Relative));

    /// <summary>nop, in its many lengths, or int3.</summary>
    private static bool IsFiller(byte* at)
    {
        while (*at is 0x66 or 0x2E)
        {
            at++;
        }

        return *at is 0x90 or 0xCC || (*at == 0x0F && at[1] == 0x1F);
    }
}
