namespace SunNet.Engine.Symbols;

/// <summary>The entries of the debug information that are read.</summary>
internal enum DieTag
{
    None = 0,
    ArrayType = 0x01,
    ClassType = 0x02,
    EnumerationType = 0x04,
    FormalParameter = 0x05,
    Member = 0x0D,
    PointerType = 0x0F,
    ReferenceType = 0x10,
    CompileUnit = 0x11,
    StructureType = 0x13,
    SubroutineType = 0x15,
    Typedef = 0x16,
    UnionType = 0x17,
    UnspecifiedParameters = 0x18,
    Inheritance = 0x1C,
    InlinedSubroutine = 0x1D,
    PointerToMemberType = 0x1F,
    SubrangeType = 0x21,
    BaseType = 0x24,
    ConstType = 0x26,
    Enumerator = 0x28,
    Subprogram = 0x2E,
    Variable = 0x34,
    VolatileType = 0x35,
    Namespace = 0x39,
    RvalueReferenceType = 0x42,
}
