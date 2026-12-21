using System.Text.RegularExpressions;

namespace SunNet.Bindings;

/// <summary>What sms_mod.h declares.</summary>
internal sealed partial record HeaderModel(
    IReadOnlyList<CStruct> Structs,
    IReadOnlyDictionary<string, CConstant> Constants,
    IReadOnlyDictionary<string, string> FunctionTypes)
{
    private readonly Dictionary<string, string> _names = new();

    /// <summary>A comment of the header with the C# names of the constants it names, and without the C structs of the payloads.</summary>
    public string Translate(string comment)
    {
        if (_names.Count == 0)
        {
            foreach ((EnumSpec spec, List<CConstant> constants) in EnumCatalog.Assign(this))
            {
                foreach (CConstant constant in constants)
                {
                    string name = Naming.Pascal(constant.Name[spec.Prefix.Length..]);
                    _names[constant.Name] = spec.Name == "EventId" ? $"Events.{name}" : $"{spec.Name}.{name}";
                }

                if (spec.Members is null)
                {
                    _names.TryAdd(spec.Prefix + "*", spec.Name);
                }
            }
        }

        comment = Payloads().Replace(comment, "");
        return CNames().Replace(comment, m => _names.GetValueOrDefault(m.Value, m.Value)).Trim();
    }

    [GeneratedRegex(@"SMS_[A-Z0-9_]+\*?")]
    private static partial Regex CNames();

    [GeneratedRegex(@"(?<=^|\. |\) )(Payload )?SmsEv\w+\.(?= |$)|No payload\.| \(SmsEv[^)]*\)")]
    private static partial Regex Payloads();
}

/// <summary>A struct, with its size and its fields' offsets in bytes on 64-bit Windows.</summary>
internal sealed record CStruct(string Name, int Size, IReadOnlyList<CField> Fields)
{
    public bool IsTable => Name.EndsWith("Api", StringComparison.Ordinal);

    public IEnumerable<CField> Functions => IsTable ? Fields.Where(f => f.Type.Contains("(*)", StringComparison.Ordinal)) : [];
}

internal sealed record CField(string Name, string Type, string Doc, int Offset);

/// <summary>An enum constant or a macro with a number. Owner is the enum it is declared in, empty for a macro.</summary>
internal sealed record CConstant(string Name, long Value, string Doc, string Owner);
