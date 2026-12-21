using System.Globalization;
using System.Text;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>Writes the C# class of one of the game's, with those inside of it.</summary>
internal sealed class ClassWriter(Catalog catalog, TypeMap types, FunctionWriter functions, HookTable hooks)
{
    // What the base of all has: a member of this name in the game gets a line under it.
    private static readonly string[] Reserved =
    [
        "Pointer", "ClassName", "Layout", "At", "As", "Destroy", "Equals", "GetHashCode", "GetType", "ToString", "Patch", "Allocate", "Made", "AllocateBare",
        "AllocateValue", "Field", "Check", "VirtualFunction", "Called", "Failed", "To", "Keep", "Copy", "CopyTo", "Blank", "StaticField", "MemberwiseClone",
        "Finalize", "Items", "ReferenceEquals", "SunNet", "System",
    ];

    private readonly FunctionWriter _functions = functions;

    /// <summary>The classes and enums inside of others, by the C# name of the one they are in.</summary>
    public ILookup<string, string> Inside { get; init; } = Array.Empty<string>().ToLookup(n => n);

    public int Methods { get; private set; }

    public int Fields { get; private set; }

    public int Overridable { get; private set; }

    public string Write(ClassModel model, string indent)
    {
        string type = catalog.TypeOf(model.Name)!, name = type[(type.LastIndexOf('.') + 1)..];
        var taken = new HashSet<string>(Reserved, StringComparer.Ordinal) { name };
        taken.UnionWith(Inside[type].Select(i => catalog.TypeOf(i)![(type.Length + 1)..]));
        EntryList fields = new(), functions = new(), slots = new();
        var body = new StringBuilder();
        var patches = new StringBuilder();
        string inner = indent + "    ";
        ClassModel? parent = catalog.BaseOf(model);
        string layout = $"global::SunNet.Engine.{type}";

        WriteConstructors(model, name, inner, functions, body);
        foreach (FieldModel field in model.Fields.Where(f => !f.Name.StartsWith("_vptr", StringComparison.Ordinal)))
        {
            WriteField(field, inner, fields, taken, body);
        }

        foreach (BaseModel other in model.Bases.Where(b => b.Offset >= 0 && b.Name != parent?.Name))
        {
            if (types.Class(other.Name) is { } known)
            {
                string at = other.Offset.ToString(CultureInfo.InvariantCulture);
                _ = body.Append(inner).AppendLine($"/// <summary>It is a {Xml(other.Name)} too.</summary>")
                    .Append(inner).AppendLine($"public {known} As{Names.Part(Names.Split(other.Name)[^1])} => At<{known}>(Check() + L_.BaseOffset(\"{other.Name}\", {at}));");
            }
        }

        WriteItems(model, inner, body);
        WriteStatics(model, inner, functions, taken, body);
        WriteMethods(model, layout, inner, functions, slots, taken, body, patches);

        var text = new StringBuilder();
        string bases = model.Bases.Count > 0 ? $" It derives from {Xml(string.Join(", ", model.Bases.Select(b => b.Name)))}." : "";
        _ = text.Append(indent).AppendLine($"/// <summary>{Xml(model.Name)}, {model.Size} bytes.{bases}</summary>")
            .Append(hooks.Write(model, indent).ReplaceLineEndings())
            .Append(indent).AppendLine($"public unsafe partial class {name} : {(parent is null ? "global::SunNet.Engine.GameClass" : types.Class(parent.Name))}, IGameClass<{layout}>")
            .Append(indent).AppendLine("{")
            .Append(inner).AppendLine($"private static readonly ClassLayout L_ = new(\"{model.Name}\", \"{Mangling.Find(model)}\", {model.Size}, {fields}, {functions}, {slots});")
            .Append(inner).AppendLine($"/// <summary>Uses one that is in the game.</summary>")
            .Append(inner).AppendLine($"protected {name}(GamePointer at) : base(at) {{ }}")
            .Append(inner).AppendLine($"static ClassLayout IGameClass<{layout}>.LayoutOf => L_;")
            .Append(inner).AppendLine($"static {layout} IGameClass<{layout}>.From(GamePointer at) => new(at);")
            .Append(inner).AppendLine("internal override ClassLayout Layout => L_;");
        if (patches.Length > 0)
        {
            _ = text.Append(inner).AppendLine($"internal override void Patch(VirtualTable table_) {{ base.Patch(table_);{patches} }}");
        }

        _ = text.Append(body);
        foreach (string nested in Inside[type])
        {
            _ = text.Append(catalog.FindEnum(nested) is { } known && !catalog.IsClass(nested) ? EnumWriter.Write(known, catalog.TypeOf(nested)!, inner) : Write(catalog.Find(nested)!, inner));
        }

        return text.Append(indent).AppendLine("}").ToString();
    }

    /// <summary>The functions and variables outside of classes, for a static class of their namespace.</summary>
    public string WriteLoose(string name, string summary, IEnumerable<GlobalModel> globals, IEnumerable<MethodModel> methods)
    {
        var body = new StringBuilder();
        var taken = new HashSet<string>(StringComparer.Ordinal) { name, "L_" };
        var functions = new EntryList();
        foreach (GlobalModel global in globals)
        {
            WriteGlobal(global, "    ", functions, taken, body);
        }

        foreach (MethodModel method in methods)
        {
            WriteMethod(method with { Name = Names.Split(method.Name)[^1] }, "    ", functions, taken, body);
        }

        return body.Length == 0 ? "" : $$"""
            /// <summary>{{summary}}</summary>
            {{hooks.Write(methods.Select(m => m with { Name = Names.Split(m.Name)[^1] }), "")}}public static unsafe class {{name}}
            {
                private static readonly ClassLayout L_ = new("", "", 0, "", {{functions}}, "");
            {{body}}}

            """;
    }

    private static string Xml(string text) => text.Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

    private static string Free(string name, HashSet<string> taken)
    {
        while (!taken.Add(name))
        {
            name += "_";
        }

        return name;
    }

    /// <summary>The element of a list of pointers of the game.</summary>
    private static string? Element(string name) => new[] { "JGadget::TList_pointer<", "JGadget::TVector_pointer<", "JSUList<", "JGadget::TList<", "JGadget::TVector<" }
        .Where(l => name.StartsWith(l, StringComparison.Ordinal) && (!l.EndsWith("TList<", StringComparison.Ordinal) && !l.EndsWith("TVector<", StringComparison.Ordinal) || name.Contains("*,", StringComparison.Ordinal)))
        .Select(l => name[l.Length..^1].Split("*,")[0].TrimEnd(' ').TrimEnd('*')).FirstOrDefault();

    private void WriteItems(ClassModel model, string indent, StringBuilder body)
    {
        (string? element, string from) = Element(model.Name) is { } own ? (own, "this")
            : model.Bases.Find(b => b.Offset > 0 && Element(b.Name) is not null) is { } list ? (Element(list.Name), $"As{Names.Part(Names.Split(list.Name)[^1])}") : (null, "");
        if (element is not null && types.Class(element) is { } known)
        {
            _ = body.Append(indent).AppendLine("/// <summary>What it holds.</summary>")
                .Append(indent).AppendLine($"public GameItems<{known}> Items => new({from});");
        }
    }

    private void WriteConstructors(ClassModel model, string name, string indent, EntryList functions, StringBuilder body)
    {
        string own = Names.Split(model.Name)[^1].Split('<')[0];
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (MethodModel method in model.Methods.Where(m => m.Name == own && m.Symbol.Contains("C4E", StringComparison.Ordinal) && catalog.HasSymbol(m.Symbol)))
        {
            if (method.Parameters is [{ } only] && only.Type == $"const {model.Name}&")
            {
                continue;
            }

            if (_functions.Signature(method, out string key) is { } signature && written.Add(key))
            {
                string call = _functions.Body(method, $"L_.Function({functions.Add(method.Symbol)})", "Allocate()", inConstructor: true)!;
                _ = body.Append(indent).AppendLine("/// <summary>Makes one, in the game's memory.</summary>")
                    .Append(indent).AppendLine($"public {name}({signature}) : base(default(GamePointer)) {{ {call} Made(); }}");
            }
        }

        if (written.Count == 0)
        {
            _ = body.Append(indent).AppendLine("/// <summary>Makes one, zeroed: the game has no constructor of it that can be called.</summary>")
                .Append(indent).AppendLine($"public {name}() : base(default(GamePointer)) => AllocateBare();");
        }
    }

    private void WriteField(FieldModel field, string indent, EntryList fields, HashSet<string> taken, StringBuilder body)
    {
        if (!Names.IsIdentifier(field.Name) || types.Field(field.Type) is not { } way)
        {
            return;
        }

        int at = fields.Add(string.Create(CultureInfo.InvariantCulture, $"{field.Name} {TypeShape.Of(field)} {field.Offset:X}"));
        string name = Free(field.Name, taken), place = $"Field(L_.Offset({at}))";
        Fields++;
        if (field.Bits > 0)
        {
            string mask = $"0x{(1UL << field.Bits) - 1:X}u";
            (string read, string write) = way.Type == "bool" ? ("!= 0", "(value ? 1u : 0u)") : ("", "(uint)value");
            string value = $"(*(uint*){place} >> {field.Bit} & {mask})";
            _ = body.Append(indent).AppendLine($"/// <summary>{Xml(field.Type)}, {field.Bits} bits.</summary>")
                .Append(indent).AppendLine($"public {way.Type} {Names.Safe(name)} {{ get => {(way.Type == "bool" ? $"{value} {read}" : $"({way.Type}){value}")}; set {{ uint* at_ = (uint*){place}; *at_ = (*at_ & ~({mask} << {field.Bit})) | (({write} & {mask}) << {field.Bit}); }} }}");
            return;
        }

        _ = body.Append(indent).AppendLine($"/// <summary>{Xml(field.Type)}</summary>")
            .Append(indent).AppendLine(way.Set is null
            ? $"public {way.Type} {Names.Safe(name)} => {way.Get.Replace("@", place, StringComparison.Ordinal)};"
            : $"public {way.Type} {Names.Safe(name)} {{ get => {way.Get.Replace("@", place, StringComparison.Ordinal)}; set => {way.Set.Replace("@", place, StringComparison.Ordinal)}; }}");
    }

    private void WriteStatics(ClassModel model, string indent, EntryList functions, HashSet<string> taken, StringBuilder body)
    {
        foreach (GlobalModel global in catalog.Globals.Where(g => g.Name.StartsWith(model.Name + "::", StringComparison.Ordinal) && Names.Split(g.Name).Count == Names.Split(model.Name).Count + 1))
        {
            WriteGlobal(global, indent, functions, taken, body);
        }
    }

    private void WriteGlobal(GlobalModel global, string indent, EntryList functions, HashSet<string> taken, StringBuilder body)
    {
        string name = Names.Split(global.Name)[^1];
        if (!Names.IsIdentifier(name) || !catalog.HasSymbol(global.Symbol) || types.Field(global.Type) is not { } way)
        {
            return;
        }

        string place = $"GameClass.StaticField(L_.Function({functions.Add(global.Symbol)}))";
        name = Names.Safe(Free(name, taken));
        string get = Outside(way.Get).Replace("@", place, StringComparison.Ordinal);
        Fields++;
        _ = body.Append(indent).AppendLine($"/// <summary>{Xml(global.Type)} {Xml(global.Name)}</summary>")
            .Append(indent).AppendLine(way.Set is null ? $"public static {way.Type} {name} => {get};"
            : $"public static {way.Type} {name} {{ get => {get}; set => {Outside(way.Set).Replace("@", place, StringComparison.Ordinal)}; }}");
    }

    private void WriteMethods(ClassModel model, string layout, string indent, EntryList functions, EntryList slots, HashSet<string> taken, StringBuilder body, StringBuilder patches)
    {
        string own = Names.Split(model.Name)[^1].Split('<')[0];
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (MethodModel method in model.Methods.Where(m => m.Name != own && Names.IsIdentifier(m.Name)))
        {
            if (method.Slot < 0)
            {
                WriteMethod(method, indent, functions, taken, body, written);
                continue;
            }

            if (IsOverride(model, method) || _functions.Signature(method, out string key) is not { } signature || !written.Add($"{method.Name}({key})"))
            {
                continue;
            }

            string name = Named(method.Name, taken), slot = $"L_.Slot({slots.Add(method.Symbol)})";
            if (_functions.Body(method, $"VirtualFunction({slot})", "Check()") is not { } call)
            {
                continue;
            }

            Methods++;
            Overridable++;
            string thunk = $"{method.Name}_{Overridable}";
            _ = body.Append(indent).AppendLine($"/// <summary>virtual {Describe(method)}</summary>")
                .Append(indent).AppendLine($"public virtual {_functions.ReturnType(method)} {name}({signature}) {call}")
                .Append(indent).AppendLine(_functions.Thunk(method, layout, name, thunk, out string address));
            _ = patches.Append($" table_.Set(\"{name.TrimStart('@')}\", {slot}, {address});");
        }
    }

    private void WriteMethod(MethodModel method, string indent, EntryList functions, HashSet<string> taken, StringBuilder body, HashSet<string>? written = null)
    {
        if (!Names.IsIdentifier(method.Name) || !catalog.HasSymbol(method.Symbol) || _functions.Signature(method, out string key) is not { } signature
            || !(written?.Add($"{method.Name}({key})") ?? true))
        {
            return;
        }

        string? call = _functions.Body(method, $"L_.Function({functions.Add(method.Symbol)})", method.IsStatic ? null : "Check()");
        if (call is null)
        {
            return;
        }

        // Functions of one name differ by what they take; a field or a class has its name for itself.
        string name = written is null ? Names.Safe(Free(method.Name, taken)) : Named(method.Name, taken);
        Methods++;
        call = method.IsStatic ? Outside(call).Replace("(delegate*", "(delegate*", StringComparison.Ordinal) : call;
        _ = body.Append(indent).AppendLine($"/// <summary>{(method.IsStatic ? "static " : "")}{Describe(method)}</summary>")
            .Append(indent).AppendLine($"public {(method.IsStatic ? "static " : "")}{_functions.ReturnType(method)} {name}({signature}) {(method.IsStatic ? "{ GameClass.CheckThread(); " + call[1..] : call)}");
    }

    private static string Named(string name, HashSet<string> taken) => Names.Safe(taken.Contains(name) ? name + "_" : name);

    private static string Describe(MethodModel method) =>
        Xml($"{method.Returns} {method.Name}({string.Join(", ", method.Parameters.Select(p => $"{p.Type} {p.Name}".Trim()))})");

    /// <summary>The same in a static class, that has not the functions of an object.</summary>
    private static string Outside(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"(?<![\w.])(At<|To\(|Blank<|Copy<)", "GameClass.$1");

    private bool IsOverride(ClassModel model, MethodModel method)
    {
        for (ClassModel? parent = catalog.BaseOf(model); parent is not null; parent = catalog.BaseOf(parent))
        {
            if (parent.Methods.Exists(m => m.Slot >= 0 && m.Name == method.Name && m.Parameters.Select(p => p.Type).SequenceEqual(method.Parameters.Select(p => p.Type))))
            {
                return true;
            }
        }

        return false;
    }
}
