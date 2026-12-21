namespace SunNet.Engine.Symbols;

/// <summary>What is read of an entry of the debug information.</summary>
internal struct Die
{
    public long Offset;
    public DieTag Tag;
    public bool HasChildren;

    /// <summary>The first entry inside of it, or the next one.</summary>
    public long Next;
    public long Sibling;
    public unsafe byte* Name;
    public unsafe byte* Symbol;
    public long Type;
    public long Specification;

    /// <summary>The function this is a copy of.</summary>
    public long Origin;
    public bool HasCode;
    public int Size;
    public int Encoding;
    public int Location;
    public int Bits;
    public int BitOffset;
    public int Slot;

    /// <summary>An enumerator's value, or the length of an array.</summary>
    public long Value;
    public bool HasLength;
    public bool IsDeclaration;
    public bool IsArtificial;
    public bool IsDeleted;
    public bool IsExternal;
    public bool IsVirtual;
}
