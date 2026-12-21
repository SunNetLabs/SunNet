using System.Text;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Files the game keeps for the mod beside the memory card. Those of a save file follow it: saved, copied and erased with it.</summary>
/// <remarks>A name has letters, digits, '.', '_' and '-', 64 at most. A file has 1 MiB at most.</remarks>
public readonly unsafe struct ModFiles
{
    private readonly int _scope;

    private ModFiles(int scope) => _scope = scope;

    /// <summary>The mod's own, whatever the save file.</summary>
    public static ModFiles Own => new(SmsConstants.FilesMod);

    /// <summary>Those of the save file being played. There are none at the title.</summary>
    public static ModFiles Current => new(SmsConstants.FilesCurrent);

    /// <summary>The mod's folder beside the memory card.</summary>
    public static string Folder => NativeText.Read(Table->Files->Dir(Self)) ?? "";

    /// <summary>Those of a save file.</summary>
    /// <param name="slot">0 for file A, 1 for B, 2 for C.</param>
    public static ModFiles OfSaveFile(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slot, 2);
        return new ModFiles(slot);
    }

    /// <summary>What is in a file, or null when there is none.</summary>
    /// <param name="name">Its name.</param>
    public byte[]? Read(string name)
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            int size = Table->Files->Read(Self, _scope, text, null, 0);
            if (size < 0)
            {
                return null;
            }

            var data = new byte[size];
            fixed (byte* to = data)
            {
                return size > 0 && Table->Files->Read(Self, _scope, text, to, (uint)size) != size ? null : data;
            }
        }
    }

    /// <summary>The text in a file, or null when there is none.</summary>
    /// <param name="name">Its name.</param>
    public string? ReadText(string name) => Read(name) is { } data ? Encoding.UTF8.GetString(data) : null;

    /// <summary>Writes a file.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="data">What to put in it.</param>
    /// <returns>False for a bad name, too much data, or no save file played.</returns>
    public bool Write(string name, ReadOnlySpan<byte> data)
    {
        fixed (byte* text = NativeText.Bytes(name))
        fixed (byte* from = data)
        {
            byte none = 0;
            return Table->Files->Write(Self, _scope, text, from is null ? &none : from, (uint)data.Length) != 0;
        }
    }

    /// <summary>Writes a file of text.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="text">What to put in it.</param>
    /// <returns>False for a bad name, too much text, or no save file played.</returns>
    public bool WriteText(string name, string text) => Write(name, Encoding.UTF8.GetBytes(text));

    /// <summary>Deletes a file.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Whether it was there.</returns>
    public bool Delete(string name)
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            return Table->Files->Remove(Self, _scope, text) != 0;
        }
    }
}
