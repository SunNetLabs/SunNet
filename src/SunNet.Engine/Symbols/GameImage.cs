using System.Globalization;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;

namespace SunNet.Engine.Symbols;

/// <summary>The game's executable file: its debug information, and the linker's names with their addresses.</summary>
internal sealed unsafe class GameImage : IDisposable
{
    private const int SectionSize = 40;
    private const int SymbolSize = 18;

    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private readonly byte* _start;
    private readonly Dictionary<string, Section> _sections = [];
    private readonly List<uint> _addresses = [0];
    private readonly byte* _symbols;
    private readonly int _symbolCount;
    private readonly byte* _strings;
    private readonly long _base;
    private readonly List<(uint Address, Section Data)> _data = [];

    /// <summary>Opens it.</summary>
    /// <param name="path">The file.</param>
    /// <exception cref="EngineException">It is no 64-bit program of Windows, with its symbols.</exception>
    public GameImage(string path)
    {
        long length = new FileInfo(path).Length;
        _file = MemoryMappedFile.CreateFromFile(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, false);
        _view = _file.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref _start);
        if (length < 0x1000 || *(ushort*)_start != 0x5A4D || *(uint*)(_start + 0x3C) > length - 0x200
            || *(uint*)(_start + *(uint*)(_start + 0x3C)) != 0x4550 || *(ushort*)(_start + *(uint*)(_start + 0x3C) + 4) != 0x8664)
        {
            throw new EngineException("The game is not a 64-bit program of Windows: SunNet.Engine cannot read this one.");
        }

        byte* header = _start + *(uint*)(_start + 0x3C);
        int sections = *(ushort*)(header + 6), optional = *(ushort*)(header + 20);
        _base = *(long*)(header + 24 + 24);
        _symbols = _start + *(uint*)(header + 12);
        _symbolCount = *(int*)(header + 16);
        if (_symbolCount == 0)
        {
            throw new EngineException("The game was built without its symbols: SunNet.Engine finds nothing by name in it.");
        }

        _strings = _symbols + ((long)_symbolCount * SymbolSize);
        byte* section = header + 24 + optional;
        for (int i = 0; i < sections; i++, section += SectionSize)
        {
            // A long name is the place of the text, after a slash.
            string name = ReadShort(section);
            if (name.StartsWith('/'))
            {
                name = Marshal.PtrToStringUTF8((nint)(_strings + int.Parse(name.AsSpan(1), CultureInfo.InvariantCulture)))!;
            }

            _addresses.Add(*(uint*)(section + 12));
            _data.Add((*(uint*)(section + 12), new Section(_start + *(uint*)(section + 20), Math.Min(*(uint*)(section + 8), *(uint*)(section + 16)))));
            _sections[name] = new Section(_start + *(uint*)(section + 20), Math.Min(*(uint*)(section + 8), *(uint*)(section + 16)));
        }
    }

    /// <summary>What a section holds, or nothing when the file has none of this name.</summary>
    public Section GetSection(string name) => _sections.GetValueOrDefault(name);

    /// <summary>The functions and variables the linker knows, with their addresses from the start of the program.</summary>
    public List<KeyValuePair<string, uint>> ReadSymbols()
    {
        var symbols = new List<KeyValuePair<string, uint>>(_symbolCount / 4);
        for (int i = 0; i < _symbolCount; i++)
        {
            byte* symbol = _symbols + ((long)i * SymbolSize);
            short section = *(short*)(symbol + 12);

            // External ones only: static functions may share a name.
            if (section > 0 && symbol[16] == 2)
            {
                string name = *(uint*)symbol == 0 ? Marshal.PtrToStringUTF8((nint)(_strings + *(uint*)(symbol + 4)))! : ReadShort(symbol);
                if (!name.StartsWith('.'))
                {
                    symbols.Add(new(name, _addresses[section] + *(uint*)(symbol + 8)));
                }
            }

            i += symbol[17];
        }

        return symbols;
    }

    /// <summary>What an address the file holds is, from the start of the program: for the tests, that look at tables no game runs with.</summary>
    /// <param name="address">Where the file has it, from the start of the program.</param>
    public uint ReadAddress(uint address)
    {
        foreach ((uint start, Section data) in _data)
        {
            if (address >= start && address + sizeof(long) <= start + data.Length)
            {
                long value = *(long*)(data.Start + (address - start));
                return value == 0 ? 0 : (uint)(value - _base);
            }
        }

        return 0;
    }

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _file.Dispose();
    }

    private static string ReadShort(byte* text)
    {
        int length = 0;
        while (length < 8 && text[length] != 0)
        {
            length++;
        }

        return Encoding.UTF8.GetString(text, length);
    }
}
