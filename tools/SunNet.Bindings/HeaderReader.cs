using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SunNet.Bindings;

/// <summary>Reads sms_mod.h: the types and their comments from clang's syntax tree, their layouts from its layout dump.</summary>
internal static partial class HeaderReader
{
    private const string Target = "x86_64-pc-windows-gnu";

    public static HeaderModel Read(string header)
    {
        string source = Path.Combine(Path.GetTempPath(), $"sunnet-bindings-{Environment.ProcessId}.c");
        File.WriteAllText(source, $"#include \"{header.Replace('\\', '/')}\"\n");
        try
        {
            string tree = Clang("-fparse-all-comments", "-Xclang", "-ast-dump=json", source);
            string layouts = Clang("-Xclang", "-fdump-record-layouts-complete", "-Xclang", "-fdump-record-layouts-simple", source);
            return Parse(tree, layouts, File.ReadAllText(header));
        }
        finally
        {
            File.Delete(source);
        }
    }

    private static string Clang(params string[] arguments)
    {
        var start = new ProcessStartInfo("clang") { RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        foreach (string argument in (string[])["-target", Target, "-ffreestanding", "-fsyntax-only", .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start) ?? throw new BindingException("clang did not start");
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new BindingException($"clang failed ({process.ExitCode})");
    }

    private static HeaderModel Parse(string tree, string layoutDump, string text)
    {
        Dictionary<string, (int Size, int[] Offsets)> layouts = Layouts().Matches(layoutDump).ToDictionary(
            m => m.Groups["name"].Value,
            m => (Number(m.Groups["size"].Value) / 8,
                m.Groups["offsets"].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(o => Number(o) / 8).ToArray()));
        var structs = new List<CStruct>();
        var constants = new Dictionary<string, CConstant>();
        var functionTypes = new Dictionary<string, string>();
        using JsonDocument document = JsonDocument.Parse(tree, new JsonDocumentOptions { MaxDepth = 512 });
        foreach (JsonElement node in Children(document.RootElement))
        {
            string name = Text(node, "name");
            switch (Text(node, "kind"))
            {
                case "RecordDecl" when name.StartsWith("Sms", StringComparison.Ordinal) && Children(node).Any(c => Text(c, "kind") == "FieldDecl"):
                    (int size, int[] offsets) = layouts.TryGetValue(name, out (int, int[]) l) ? l : throw new BindingException($"no layout of {name}");
                    structs.Add(new CStruct(name, size, [.. Children(node).Where(c => Text(c, "kind") == "FieldDecl")
                        .Select((c, i) => new CField(Text(c, "name"), TypeOf(c), Comment(c), offsets[i]))]));
                    break;
                case "EnumDecl":
                    AddEnum(node, name, constants);
                    break;
                case "TypedefDecl" when TypeOf(node).Contains("(*)", StringComparison.Ordinal):
                    functionTypes[name] = TypeOf(node);
                    break;
            }
        }

        AddMacros(text, constants);
        return new HeaderModel(structs, constants, functionTypes);
    }

    private static void AddEnum(JsonElement node, string name, Dictionary<string, CConstant> constants)
    {
        long next = 0;
        foreach (JsonElement constant in Children(node).Where(c => Text(c, "kind") == "EnumConstantDecl"))
        {
            JsonElement value = Children(constant).FirstOrDefault(c => Text(c, "kind") == "ConstantExpr");
            next = value.ValueKind == JsonValueKind.Object ? long.Parse(Text(value, "value"), CultureInfo.InvariantCulture) : next;
            constants.Add(Text(constant, "name"), new CConstant(Text(constant, "name"), next++, Comment(constant), name.Length > 0 ? name : "(anonymous)"));
        }
    }

    private static void AddMacros(string text, Dictionary<string, CConstant> constants)
    {
        foreach (Match macro in Macros().Matches(text))
        {
            string name = macro.Groups["name"].Value;
            string value = Casts().Replace(macro.Groups["value"].Value, "").Trim('(', ')', ' ', '\t').TrimEnd('u');
            bool hex = value.StartsWith("0x", StringComparison.Ordinal);
            if (long.TryParse(hex ? value[2..] : value, hex ? NumberStyles.HexNumber : NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
            {
                constants.Add(name, new CConstant(name, number, Clean(macro.Groups["doc"].Value), ""));
            }
        }
    }

    private static string Comment(JsonElement node) => Clean(string.Join(' ', Children(node)
        .Where(c => Text(c, "kind") == "FullComment").SelectMany(Texts)));

    private static IEnumerable<string> Texts(JsonElement node) =>
        Text(node, "kind") is "TextComment" or "InlineCommandComment" ? [Text(node, "text")] : Children(node).SelectMany(Texts);

    // Section rules ("---- events") are not about what follows them.
    private static string Clean(string comment) => Spaces().Replace(Rules().Replace(comment, ""), " ").Trim();

    private static IEnumerable<JsonElement> Children(JsonElement node) =>
        node.TryGetProperty("inner", out JsonElement inner) ? inner.EnumerateArray() : [];

    private static string Text(JsonElement node, string property) =>
        node.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static string TypeOf(JsonElement node) => node.TryGetProperty("type", out JsonElement type) ? Text(type, "qualType") : "";

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"Type: (?:struct )?(?<name>\w+)\s+Layout: <ASTRecordLayout\s+Size:(?<size>\d+).*?FieldOffsets: \[(?<offsets>[^\]]*)\]", RegexOptions.Singleline)]
    private static partial Regex Layouts();

    [GeneratedRegex(@"^#define[ \t]+(?<name>SMS_\w+)[ \t]+(?<value>[^\s/][^/\r\n]*?)[ \t]*(?:/\*(?<doc>.*?)\*/)?[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Macros();

    [GeneratedRegex(@"\(\w+_t\)")]
    private static partial Regex Casts();

    [GeneratedRegex(@"-{10,}.*?($|(?=/\*))")]
    private static partial Regex Rules();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
