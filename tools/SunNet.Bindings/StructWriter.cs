using System.Text;

namespace SunNet.Bindings;

/// <summary>Writes the structs and the tables of functions as the game lays them out.</summary>
internal static class StructWriter
{
    public static string Write(HeaderModel model)
    {
        var text = new StringBuilder(Naming.FileHeader("using System.Runtime.InteropServices;\n\nnamespace SunNet.Native;"));
        text.Append("\n/// <summary>The numbers of the header that are no enum's.</summary>\npublic static class SmsConstants\n{\n");
        foreach (CConstant constant in EnumCatalog.Constants.Select(c => model.Constants[c]))
        {
            text.Append(Naming.Doc(model.Translate(constant.Doc.Length > 0 ? constant.Doc : constant.Name + "."), "    "));
            text.Append($"    public const {(constant.Value > int.MaxValue ? "uint" : "int")} {Naming.Pascal(constant.Name[4..])} = {constant.Value};\n");
        }

        text.Append("}\n\n/// <summary>A loaded mod, as the game holds it: only ever a pointer.</summary>\npublic struct SmsMod;\n");
        foreach (CStruct type in model.Structs.Where(s => !TypeMap.Handwritten.ContainsKey(s.Name)))
        {
            text.Append($"\n/// <summary>{type.Name} of sms_mod.h.</summary>\n[StructLayout(LayoutKind.Sequential)]\npublic unsafe struct {type.Name}\n{{\n");
            foreach (CField field in type.Fields)
            {
                string name = Naming.Pascal(field.Name);
                text.Append(Naming.Doc(model.Translate(field.Doc.Length > 0 ? field.Doc : field.Name + "."), "    "));
                text.Append(TypeMap.Array(field.Type) is (string element, int count)
                    ? $"    public fixed {TypeMap.Map(element, model)} {name}[{count}];\n"
                    : $"    public {TypeMap.Map(field.Type, model)} {name};\n");
            }

            text.Append("}\n");
        }

        return text.ToString();
    }
}
