namespace SunNet.Engine.Machine;

/// <summary>An instruction of the processor: how long it is, and what in it depends on where it is.</summary>
/// <param name="Length">Its bytes, 0 for one that is not known.</param>
/// <param name="Relative">Where in it is an address counted from its end, or 0.</param>
/// <param name="RelativeSize">The bytes of that address: 1 or 4.</param>
/// <param name="IsBranch">That address is where it goes, and not what it reads.</param>
/// <param name="IsEnd">What follows does not come after it: it returns, or goes away for good.</param>
internal readonly record struct Instruction(int Length, int Relative, int RelativeSize, bool IsBranch, bool IsEnd)
{
    // What follows the opcode.
    private const int None = 0, Operand = 1, Byte = 2, Word = 4, Long = 8, Branch = 16, Unknown = 32;

    /// <summary>Reads the one at an address, of a 64-bit program.</summary>
    public static unsafe Instruction Read(byte* start)
    {
        byte* at = start;
        bool isNarrow = false, isWide = false;
        for (; ; at++)
        {
            isNarrow |= *at == 0x66;
            if (*at is not (0x66 or 0x67 or 0xF2 or 0xF3 or 0xF0 or 0x2E or 0x36 or 0x3E or 0x26 or 0x64 or 0x65))
            {
                break;
            }
        }

        if ((*at & 0xF0) == 0x40)
        {
            isWide = (*at++ & 8) != 0;
        }

        int code = *at++, form;
        bool isEnd = false;
        switch (code)
        {
            case 0x0F when *at == 0x38:
                at += 2;
                form = Operand;
                break;
            case 0x0F when *at == 0x3A:
                at += 2;
                form = Operand | Byte;
                break;
            case 0x0F:
                form = OfSecond(*at);
                isEnd = *at++ == 0x0B;
                break;
            case 0xC5:
                form = OfVector(1, at[1]);
                at += 2;
                break;
            case 0xC4:
                form = OfVector(*at & 0x1F, at[2]);
                at += 3;
                break;
            case 0x62:
                form = OfVector(*at & 7, at[3]);
                at += 4;
                break;
            default:
                form = OfFirst(code, *at, isWide);
                isEnd = code is 0xC2 or 0xC3 or 0xE9 or 0xEB or 0xCC || (code == 0xFF && (*at >> 3 & 6) == 4);
                break;
        }

        if ((form & Unknown) != 0)
        {
            return default;
        }

        int relative = 0;
        if ((form & Operand) != 0)
        {
            int mode = *at >> 6, register = *at++ & 7;
            int from = register == 4 && mode != 3 ? *at++ & 7 : register;
            if (mode == 0 && from == 5)
            {
                relative = register == 5 ? (int)(at - start) : 0;
                at += 4;
            }

            at += mode switch { 1 => 1, 2 => 4, _ => 0 };
        }

        int size = (form & Byte) != 0 ? 1 : 0;
        size += (form & Word) != 0 ? 2 : 0;
        size += (form & Long) == 0 ? 0 : isNarrow && !isWide && (form & Branch) == 0 ? 2 : code is >= 0xB8 and <= 0xBF && isWide ? 8 : 4;
        size += code is >= 0xA0 and <= 0xA3 ? 8 : 0;
        bool isBranch = (form & Branch) != 0;
        return new Instruction((int)(at - start) + size, isBranch ? (int)(at - start) : relative, isBranch ? size : 4, isBranch, isEnd);
    }

    private static int OfFirst(int code, int next, bool isWide) => code switch
    {
        < 0x40 => (code & 7) switch { < 4 => Operand, 4 => Byte, 5 => Long, _ => Unknown },
        0x63 or 0x8D or (>= 0x84 and <= 0x8F) or (>= 0xD0 and <= 0xD3) or (>= 0xD8 and <= 0xDF) or 0xFE or 0xFF => Operand,
        0x68 or 0xA9 or (>= 0xB8 and <= 0xBF) => Long,
        0x69 or 0x81 or 0xC7 => Operand | Long,
        0x6A or 0xA8 or (>= 0xB0 and <= 0xB7) or 0xCD or (>= 0xE4 and <= 0xE7) => Byte,
        0x6B or 0x80 or 0x83 or 0xC0 or 0xC1 or 0xC6 => Operand | Byte,
        (>= 0x70 and <= 0x7F) or (>= 0xE0 and <= 0xE3) or 0xEB => Byte | Branch,
        0xC2 or 0xCA => Word,
        0xC8 => Word | Byte,
        0xE8 or 0xE9 => Long | Branch,
        0xF6 => (next >> 3 & 7) < 2 ? Operand | Byte : Operand,
        0xF7 => (next >> 3 & 7) < 2 ? Operand | Long : Operand,
        0x60 or 0x61 or 0x82 or 0x9A or 0xCE or 0xD4 or 0xD5 or 0xD6 or 0xEA => Unknown,
        _ => None,
    };

    private static int OfSecond(int code) => code switch
    {
        0x05 or 0x06 or 0x08 or 0x09 or 0x0B or (>= 0x30 and <= 0x37) or 0x77 or 0xA0 or 0xA1 or 0xA2 or 0xA8 or 0xA9 or 0xAA or (>= 0xC8 and <= 0xCF) => None,
        >= 0x80 and <= 0x8F => Long | Branch,
        (>= 0x70 and <= 0x73) or 0xA4 or 0xAC or 0xBA or 0xC2 or 0xC4 or 0xC5 or 0xC6 => Operand | Byte,
        0x04 or 0x07 or 0x0A or 0x0C or 0x0E or 0x0F or (>= 0x24 and <= 0x27) or 0x36 or 0x39 or (>= 0x3B and <= 0x3F) => Unknown,
        _ => Operand,
    };

    private static int OfVector(int map, int code) => map switch
    {
        1 => code == 0x77 ? None : OfSecond(code) & (Operand | Byte),
        2 or 5 or 6 => Operand,
        3 => Operand | Byte,
        _ => Unknown,
    };
}
