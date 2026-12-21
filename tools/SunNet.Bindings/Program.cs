using SunNet.Bindings;

string root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
string header = Path.Combine(root, "external", "sms-mod-sdk", "sms_mod.h");
if (!File.Exists(header))
{
    Console.Error.WriteLine($"{header} is missing: run this from the root of the repository, or pass it as the argument.");
    return 1;
}

try
{
    HeaderModel model = HeaderReader.Read(header);
    string library = Path.Combine(root, "src", "SunNet");
    string tests = Path.Combine(root, "tests", "SunNet.Tests");
    Write(Path.Combine(library, "Enums.g.cs"), EnumWriter.Write(model));
    Write(Path.Combine(library, "Native", "Structs.g.cs"), StructWriter.Write(model));
    Write(Path.Combine(library, "Events.g.cs"), EventWriter.Write(model));
    Write(Path.Combine(tests, "NativeLayouts.g.cs"), LayoutWriter.Write(model));
    Write(Path.Combine(root, "tests", "SunNet.SmokeMod", "EveryEvent.g.cs"), EventReaderWriter.Write(model));
    Console.WriteLine($"{model.Structs.Count} structs, {model.Structs.Sum(s => s.Functions.Count())} functions, "
        + $"{EventCatalog.All.Count} events, {EnumCatalog.All.Count} enums");
    return 0;
}
catch (BindingException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static void Write(string path, string text)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, text.ReplaceLineEndings("\n"));
}
