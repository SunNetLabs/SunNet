using System.Text;

namespace SunNet.Bindings;

/// <summary>Writes the enums of the library.</summary>
internal static class EnumWriter
{
    public static string Write(HeaderModel model)
    {
        var text = new StringBuilder(Naming.FileHeader("namespace SunNet;"));
        foreach ((EnumSpec spec, List<CConstant> constants) in EnumCatalog.Assign(model))
        {
            if (constants.Count == 0)
            {
                throw new BindingException($"{spec.Name} has no constant");
            }

            text.Append('\n').Append(Naming.Doc(spec.Summary, "")).Append(spec.Flags ? "[System.Flags]\n" : "");
            text.Append($"public enum {spec.Name} : {spec.Base}\n{{\n{spec.Extra}");
            if (spec.Flags && constants.All(c => c.Value != 0))
            {
                text.Append("    /// <summary>None of them.</summary>\n    None = 0,\n");
            }

            foreach (CConstant constant in constants)
            {
                string name = Naming.Pascal(constant.Name[spec.Prefix.Length..]);
                string doc = constant.Doc.Length > 0 ? model.Translate(constant.Doc) : constant.Name + ".";
                text.Append(Naming.Doc(doc, "    ")).Append($"    {name} = {Literal(constant.Value, spec)},\n");
            }

            text.Append("}\n");
        }

        return text.ToString();
    }

    private static string Literal(long value, EnumSpec spec) => spec.Flags || value > 0xFFFF ? $"0x{value:X}" : $"{value}";
}
