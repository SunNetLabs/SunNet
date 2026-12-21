using System.Runtime.InteropServices;

namespace SunNet.Engine.Symbols;

/// <summary>Reads the entries of one source file of the game.</summary>
internal sealed unsafe class UnitReader
{
    private readonly byte* _start;
    private readonly byte* _strings;
    private readonly byte* _lineStrings;
    private readonly bool _wide;
    private readonly int _addressSize;
    private readonly Dictionary<long, Abbreviation> _abbreviations = [];
    private readonly long _offset;

    /// <summary>Reads the header of a unit.</summary>
    /// <param name="image">The game's file.</param>
    /// <param name="offset">Where the unit starts in the debug information.</param>
    public UnitReader(GameImage image, long offset)
    {
        _start = image.GetSection(".debug_info").Start;
        _strings = image.GetSection(".debug_str").Start;
        _lineStrings = image.GetSection(".debug_line_str").Start;
        _offset = offset;
        byte* at = _start + offset;
        if (Take<uint>(ref at) == 0xFFFFFFFF)
        {
            _wide = true;
            _ = Take<long>(ref at);
        }

        int version = Take<ushort>(ref at);
        long abbreviations;
        if (version >= 5)
        {
            _ = Take<byte>(ref at);
            _addressSize = Take<byte>(ref at);
            abbreviations = TakeOffset(ref at);
        }
        else
        {
            abbreviations = TakeOffset(ref at);
            _addressSize = Take<byte>(ref at);
        }

        First = at - _start;
        ReadAbbreviations(image.GetSection(".debug_abbrev").Start + abbreviations);
    }

    /// <summary>Its first entry.</summary>
    public long First { get; }

    /// <summary>Where the units of the game start.</summary>
    public static List<long> FindUnits(GameImage image)
    {
        Section information = image.GetSection(".debug_info");
        var units = new List<long>();
        long at = 0;
        while (at + 4 < information.Length)
        {
            units.Add(at);
            long length = *(uint*)(information.Start + at);
            at += length == 0xFFFFFFFF ? *(long*)(information.Start + at + 4) + 12 : length + 4;
        }

        return units;
    }

    public static string? Text(byte* text) => text is null ? null : Marshal.PtrToStringUTF8((nint)text);

    /// <summary>Reads an entry. Its tag is None at the end of a list.</summary>
    public void Read(long offset, out Die die)
    {
        die = new Die { Offset = offset, Location = -1, Slot = -1 };
        byte* at = _start + offset;
        long code = TakeUnsigned(ref at);
        if (code == 0)
        {
            die.Next = at - _start;
            return;
        }

        Abbreviation kind = _abbreviations[code];
        die.Tag = kind.Tag;
        die.HasChildren = kind.HasChildren;
        foreach ((int name, int form, long constant) in kind.Attributes)
        {
            byte* text = null;
            long value = TakeValue(ref at, form, constant, ref text);
            switch (name)
            {
                case 0x01: die.Sibling = value; break;
                case 0x03: die.Name = text; break;
                case 0x0B: die.Size = (int)value; break;
                case 0x0D: die.Bits = (int)value; break;
                case 0x11 or 0x55: die.HasCode = true; break;
                case 0x31: die.Origin = value; break;
                case 0x1C: die.Value = value; break;
                case 0x34: die.IsArtificial = value != 0; break;
                case 0x38: die.Location = (int)value; break;
                case 0x3C: die.IsDeclaration = value != 0; break;
                case 0x3E: die.Encoding = (int)value; break;
                case 0x3F: die.IsExternal = value != 0; break;
                case 0x47: die.Specification = value; break;
                case 0x49: die.Type = value; break;
                case 0x4C: die.IsVirtual = value != 0; break;
                case 0x4D: die.Slot = (int)value; break;
                case 0x6B: die.BitOffset = (int)value; break;
                case 0x8A: die.IsDeleted = value != 0; break;
                case 0x6E or 0x2007: die.Symbol = text; break;

                // The last index of an array, or its length.
                case 0x2F or 0x37:
                    die.Value = name == 0x2F ? value + 1 : value;
                    die.HasLength = true;
                    break;
                default: break;
            }
        }

        die.Next = at - _start;
    }

    /// <summary>Where the entry after this one is, past those inside of it.</summary>
    public long Skip(in Die die)
    {
        if (!die.HasChildren)
        {
            return die.Next;
        }

        if (die.Sibling != 0)
        {
            return die.Sibling;
        }

        long at = die.Next;
        while (true)
        {
            Read(at, out Die inner);
            if (inner.Tag == DieTag.None)
            {
                return inner.Next;
            }

            at = Skip(inner);
        }
    }

    private static T Take<T>(ref byte* at)
        where T : unmanaged
    {
        T value = *(T*)at;
        at += sizeof(T);
        return value;
    }

    private static long TakeUnsigned(ref byte* at)
    {
        long value = 0;
        int shift = 0;
        byte part;
        do
        {
            part = *at++;
            value |= (long)(part & 0x7F) << shift;
            shift += 7;
        }
        while ((part & 0x80) != 0);
        return value;
    }

    private static long TakeSigned(ref byte* at)
    {
        byte* start = at;
        long value = TakeUnsigned(ref at);
        int shift = (int)(at - start) * 7;
        return shift < 64 && (at[-1] & 0x40) != 0 ? value | (-1L << shift) : value;
    }

    /// <summary>The number a block stands for: the ones read hold a slot or an offset.</summary>
    private static long TakeBlock(ref byte* at, long length)
    {
        byte* block = at;
        at += length;
        if (length < 2 || *block is not (0x10 or 0x23))
        {
            return -1;
        }

        block++;
        return TakeUnsigned(ref block);
    }

    private long TakeOffset(ref byte* at) => _wide ? Take<long>(ref at) : Take<uint>(ref at);

    private void ReadAbbreviations(byte* at)
    {
        while (TakeUnsigned(ref at) is long code && code != 0)
        {
            var tag = (DieTag)TakeUnsigned(ref at);
            bool children = *at++ != 0;
            var attributes = new List<(int, int, long)>();
            while (true)
            {
                int name = (int)TakeUnsigned(ref at), form = (int)TakeUnsigned(ref at);
                long value = form == 0x21 ? TakeSigned(ref at) : 0;
                if (name == 0 && form == 0)
                {
                    break;
                }

                attributes.Add((name, form, value));
            }

            _abbreviations[code] = new Abbreviation(tag, children, [.. attributes]);
        }
    }

    private long TakeValue(ref byte* at, int form, long constant, ref byte* text)
    {
        switch (form)
        {
            case 0x01: return _addressSize == 8 ? Take<long>(ref at) : Take<uint>(ref at);
            case 0x03: return TakeBlock(ref at, Take<ushort>(ref at));
            case 0x04: return TakeBlock(ref at, Take<uint>(ref at));
            case 0x05: return Take<ushort>(ref at);
            case 0x06: return Take<uint>(ref at);
            case 0x07 or 0x20: return Take<long>(ref at);
            case 0x08:
                text = at;
                while (*at++ != 0)
                {
                }

                return 0;
            case 0x09 or 0x18: return TakeBlock(ref at, TakeUnsigned(ref at));
            case 0x0A: return TakeBlock(ref at, Take<byte>(ref at));
            case 0x0B or 0x0C: return Take<byte>(ref at);
            case 0x0D: return TakeSigned(ref at);
            case 0x0E:
                text = _strings + TakeOffset(ref at);
                return 0;
            case 0x0F or 0x22 or 0x23: return TakeUnsigned(ref at);
            case 0x10 or 0x17: return TakeOffset(ref at);
            case 0x11: return _offset + Take<byte>(ref at);
            case 0x12: return _offset + Take<ushort>(ref at);
            case 0x13: return _offset + Take<uint>(ref at);
            case 0x14: return _offset + Take<long>(ref at);
            case 0x15: return _offset + TakeUnsigned(ref at);
            case 0x19: return 1;
            case 0x1E:
                at += 16;
                return 0;
            case 0x1F:
                text = _lineStrings + TakeOffset(ref at);
                return 0;
            case 0x21: return constant;
            default: throw new EngineException($"The game's debug information has a form SunNet does not know: 0x{form:X}.");
        }
    }
}
