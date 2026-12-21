using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace SunNet.Engine.Symbols;

/// <summary>Reads the types, functions and variables of the game in its debug information.</summary>
/// <remarks>
/// A type is written as in C++, a constant pointer as if it was not: u8, const Vec*, f32, bool, TMario, TMario*, f32[3][4], enum EName, fn* for a function's address and
/// fn:: for a member's.
/// </remarks>
internal sealed unsafe class DwarfReader
{
    private readonly UnitReader _unit;
    private readonly ProgramModel _program;
    private readonly bool _signatures;
    private readonly long _order;
    private readonly Dictionary<long, string> _names = [];
    private readonly Dictionary<long, string> _types = [];

    private DwarfReader(UnitReader unit, ProgramModel program, bool signatures, long order)
    {
        _unit = unit;
        _program = program;
        _signatures = signatures;
        _order = order;
    }

    /// <summary>Reads everything.</summary>
    /// <param name="image">The game's file.</param>
    /// <param name="signatures">Reads what functions take and return, enums and variables too: only the generator needs them.</param>
    /// <exception cref="EngineException">The file has no debug information.</exception>
    public static ProgramModel Read(GameImage image, bool signatures)
    {
        if (image.GetSection(".debug_info").Length == 0)
        {
            throw new EngineException("The game was built without its debug information: SunNet.Engine cannot know its classes.");
        }

        var program = new ProgramModel();
        _ = Parallel.ForEach(UnitReader.FindUnits(image), offset => new DwarfReader(new UnitReader(image, offset), program, signatures, offset).ReadUnit());
        return program;
    }

    /// <summary>Two files may have different things of one name: the first file counts.</summary>
    private static void Add<T>(ConcurrentDictionary<string, T> to, string name, T item)
        where T : IOrdered => _ = to.AddOrUpdate(name, item, (_, known) => known.Order <= item.Order ? known : item);

    private static bool IsClass(DieTag tag) => tag is DieTag.ClassType or DieTag.StructureType or DieTag.UnionType;

    /// <summary>The game's own source files, and not the port's: they come from the decompilation, patched or not.</summary>
    private static bool IsGame(string? file) =>
        file?.Replace('\\', '/') is { } path && (path.Contains("patched/", StringComparison.Ordinal) || path.Contains("/decomp/", StringComparison.Ordinal));

    private void ReadUnit()
    {
        _unit.Read(_unit.First, out Die unit);
        if (unit.Tag == DieTag.CompileUnit && unit.HasChildren && IsGame(UnitReader.Text(unit.Name)))
        {
            NameTypes(unit.Next, "");
            ReadScope(unit.Next, "", inClass: false);
        }
    }

    /// <summary>Notes the full names of the classes and enums: types refer to them before they come.</summary>
    private void NameTypes(long at, string scope)
    {
        while (true)
        {
            _unit.Read(at, out Die die);
            if (die.Tag == DieTag.None)
            {
                return;
            }

            if (IsClass(die.Tag) || die.Tag is DieTag.EnumerationType or DieTag.Namespace)
            {
                string? name = (UnitReader.Text(die.Name) ?? (die.Tag == DieTag.Namespace ? "unnamed" : null)) is { } own ? scope + own : _names.GetValueOrDefault(die.Specification);
                if (name is not null)
                {
                    _names[die.Offset] = name;
                }

                if (die.HasChildren && die.Tag != DieTag.EnumerationType)
                {
                    NameTypes(die.Next, name is null ? scope : name + "::");
                }
            }
            else if (die.Tag == DieTag.Typedef && die.Type != 0)
            {
                // typedef struct { ... } Vec: the class has no other name.
                _unit.Read(die.Type, out Die type);
                if (type.Name is null && type.Specification == 0 && (IsClass(type.Tag) || type.Tag == DieTag.EnumerationType))
                {
                    _ = _names.TryAdd(type.Offset, scope + UnitReader.Text(die.Name));
                }
            }

            at = _unit.Skip(die);
        }
    }

    private void ReadScope(long at, string scope, bool inClass)
    {
        while (true)
        {
            _unit.Read(at, out Die die);
            switch (die.Tag)
            {
                case DieTag.None:
                    return;
                case DieTag.Namespace when die.HasChildren:
                    ReadScope(die.Next, _names.TryGetValue(die.Offset, out string? inner) ? inner + "::" : scope, false);
                    break;
                case DieTag.ClassType or DieTag.StructureType or DieTag.UnionType:
                    ReadClass(die);
                    break;
                case DieTag.EnumerationType:
                    ReadEnum(die);
                    break;
                case DieTag.Subprogram when _signatures && !inClass && die.IsExternal && die.Name is not null:
                    MethodModel function = ReadMethod(die);

                    // The file that has the function names what it takes, those that only call it often do not.
                    long order = function.Parameters.All(p => p.Name.Length > 0) ? _order : _order + int.MaxValue;
                    Add(_program.Functions, function.Symbol, function with { Name = scope + function.Name, IsStatic = true, Order = order });
                    break;
                case DieTag.Variable when _signatures && !inClass && die.IsExternal && die.Name is not null:
                    AddGlobal(die, scope);
                    break;
                default:
                    break;
            }

            at = _unit.Skip(die);
        }
    }

    private void AddGlobal(in Die die, string scope)
    {
        string name = UnitReader.Text(die.Name)!;
        string symbol = UnitReader.Text(die.Symbol) ?? name;
        string type = TypeOf(die.Type);

        // A declaration may have an array without its length: another file has it.
        if (!type.Contains("[]", StringComparison.Ordinal))
        {
            Add(_program.Globals, symbol, new GlobalModel(scope + name, symbol, type) { Order = _order });
        }
    }

    private void ReadEnum(in Die die)
    {
        if (!_signatures || die.IsDeclaration || !_names.TryGetValue(die.Offset, out string? name))
        {
            return;
        }

        var values = new List<(string, long)>();
        long at = die.Next;
        while (die.HasChildren)
        {
            _unit.Read(at, out Die value);
            if (value.Tag == DieTag.None)
            {
                break;
            }

            values.Add((UnitReader.Text(value.Name)!, value.Value));
            at = _unit.Skip(value);
        }

        string type = die.Type != 0 ? TypeOf(die.Type) : die.Size switch { 1 => "u8", 2 => "u16", 8 => "u64", _ => "u32" };
        Add(_program.Enums, name, new EnumModel(name, type, values) { Order = _order });
    }

    private void ReadClass(in Die die)
    {
        bool known = _names.TryGetValue(die.Offset, out string? name);
        if (die.HasChildren)
        {
            // The classes inside of it: this file may know them better than others.
            ReadScope(die.Next, "", inClass: true);
        }

        if (!known || die.IsDeclaration || (!_signatures && _program.Classes.TryGetValue(name!, out ClassModel? other) && other.Order <= _order))
        {
            return;
        }

        var model = new ClassModel(name!, die.Size) { Order = _order, IsUnion = die.Tag == DieTag.UnionType };
        if (die.HasChildren)
        {
            ReadMembers(die.Next, model, 0);
        }

        Add(_program.Classes, name!, model);
    }

    private void ReadMembers(long at, ClassModel model, int offset)
    {
        while (true)
        {
            _unit.Read(at, out Die die);
            switch (die.Tag)
            {
                case DieTag.None:
                    return;
                case DieTag.Inheritance:
                    model.Bases.Add(new BaseModel(TypeOf(die.Type), die.IsVirtual ? -1 : Math.Max(die.Location, 0)));
                    break;
                case DieTag.Member or DieTag.Variable when die.Name is not null && (die.Tag == DieTag.Variable || die.IsDeclaration):
                    if (_signatures)
                    {
                        AddGlobal(die, model.Name + "::");
                    }

                    break;
                case DieTag.Member:
                    ReadField(die, model, offset);
                    break;
                case DieTag.Subprogram when die.Name is not null && !die.IsArtificial && !die.IsDeleted && (_signatures || die.IsVirtual || model.Methods.Count == 0):
                    model.Methods.Add(ReadMethod(die));
                    break;
                default:
                    break;
            }

            at = _unit.Skip(die);
        }
    }

    private void ReadField(in Die die, ClassModel model, int offset)
    {
        offset += Math.Max(die.Location, 0);
        if (die.Name is not null)
        {
            string name = UnitReader.Text(die.Name)!, type = TypeOf(die.Type);
            model.Fields.Add(die.Bits == 0 ? new FieldModel(name, type, offset) : new FieldModel(name, type, offset + (die.BitOffset / 32 * 4), die.BitOffset % 32, die.Bits));
            return;
        }

        // What an unnamed union or struct holds is used as the class's own.
        _unit.Read(die.Type, out Die inner);
        if (IsClass(inner.Tag) && inner.HasChildren)
        {
            ReadMembers(inner.Next, model, offset);
        }
    }

    private MethodModel ReadMethod(in Die die)
    {
        // A constructor has no name for the linker here: it has several.
        string name = UnitReader.Text(die.Name)!, symbol = UnitReader.Text(die.Symbol) ?? name;
        if (!_signatures)
        {
            return new MethodModel(name, symbol, "", [], false, die.IsVirtual ? die.Slot : -1);
        }

        bool onObject = false;
        var parameters = new List<ParameterModel>();
        long at = die.Next;
        while (die.HasChildren)
        {
            _unit.Read(at, out Die parameter);
            if (parameter.Tag == DieTag.None)
            {
                break;
            }

            if (parameter.Tag == DieTag.FormalParameter && parameter.IsArtificial)
            {
                onObject = true;
            }
            else if (parameter.Tag == DieTag.FormalParameter)
            {
                parameters.Add(new ParameterModel(UnitReader.Text(parameter.Name) ?? "", TypeOf(parameter.Type)));
            }
            else if (parameter.Tag == DieTag.UnspecifiedParameters)
            {
                parameters.Add(new ParameterModel("", "..."));
            }

            at = _unit.Skip(parameter);
        }

        return new MethodModel(name, symbol, TypeOf(die.Type), parameters, !onObject, die.IsVirtual ? die.Slot : -1);
    }

    private string TypeOf(long offset)
    {
        if (offset == 0)
        {
            return "void";
        }

        if (!_types.TryGetValue(offset, out string? type))
        {
            type = ReadType(offset);
            _types[offset] = type;
        }

        return type;
    }

    private string ReadType(long offset)
    {
        _unit.Read(offset, out Die die);
        switch (die.Tag)
        {
            case DieTag.VolatileType or DieTag.Typedef:
                return TypeOf(die.Type);
            case DieTag.ConstType:
                string constant = TypeOf(die.Type);
                return constant.EndsWith('*') || constant.StartsWith("const ", StringComparison.Ordinal) ? constant : "const " + constant;
            case DieTag.PointerType:
                return TypeOf(die.Type) + "*";
            case DieTag.ReferenceType or DieTag.RvalueReferenceType:
                return TypeOf(die.Type) + "&";
            case DieTag.SubroutineType:
                return "fn";
            case DieTag.PointerToMemberType:
                return TypeOf(die.Type) + "::";
            case DieTag.EnumerationType:
                return "enum " + (_names.GetValueOrDefault(offset) ?? "");
            case DieTag.ClassType or DieTag.StructureType or DieTag.UnionType:
                return _names.GetValueOrDefault(offset) ?? $"unnamed {die.Size}";
            case DieTag.ArrayType:
                return ReadArray(die);
            case DieTag.BaseType:
                return (die.Encoding, die.Size) switch
                {
                    (2, _) => "bool",
                    (4, int size) => $"f{size * 8}",
                    (6 or 8, 1) when UnitReader.Text(die.Name) == "char" => "char",
                    (5 or 6 or 13, int size) => $"s{size * 8}",
                    (_, int size) => $"u{size * 8}",
                };
            default:
                return UnitReader.Text(die.Name) ?? "void";
        }
    }

    private string ReadArray(in Die die)
    {
        var lengths = new StringBuilder();
        long at = die.Next;
        while (die.HasChildren)
        {
            _unit.Read(at, out Die range);
            if (range.Tag == DieTag.None)
            {
                break;
            }

            _ = lengths.Append('[').Append(range.HasLength ? range.Value.ToString(CultureInfo.InvariantCulture) : "").Append(']');
            at = _unit.Skip(range);
        }

        // An array of a type that is an array itself: Mtx[2] is f32[2][3][4].
        string type = TypeOf(die.Type);
        int inner = type.EndsWith(']') ? type.IndexOf('[', StringComparison.Ordinal) : type.Length;
        return type.Insert(inner, lengths.ToString());
    }
}
