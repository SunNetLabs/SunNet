using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using SunNet.Engine;
using SunNet.Generators;

namespace SunNet.Scripting;

/// <summary>Compiles the files of a script as the .NET SDK compiles a mod's project.</summary>
internal static class ScriptCompiler
{
    private const int MostErrors = 20;

    // What <ImplicitUsings> brings a project, and SunNet's package.
    private const string GlobalUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using SunNet;
        """;

    private static readonly CSharpParseOptions Parsing = new(LanguageVersion.Latest);

    private static readonly CSharpCompilationOptions Options = new(
        OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable);

    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(FindReferences);

    /// <summary>Compiles a script, or takes what was kept of the same files compiled before.</summary>
    /// <param name="name">The script's id.</param>
    /// <param name="folder">Its folder.</param>
    /// <param name="cache">Where compiled scripts are kept.</param>
    /// <param name="warn">Takes what its author should know of the hooks, when it is compiled.</param>
    /// <exception cref="ScriptException">The compiler refuses it.</exception>
    public static byte[] Compile(string name, string folder, string cache, Action<string> warn)
    {
        FileInfo[] files = ScriptSources.Find(folder);
        if (files.Length == 0)
        {
            throw new ScriptException("There is no .cs file in the script's folder.");
        }

        (string Path, string Text)[] sources = [.. files.Select(f => (f.FullName, ReadShared(f.FullName)))];
        string key = Key(sources);
        string library = Path.Combine(cache, name + ".dll"), keyFile = Path.Combine(cache, name + ".key");
        if (File.Exists(library) && File.Exists(keyFile) && File.ReadAllText(keyFile) == key)
        {
            return File.ReadAllBytes(library);
        }

        byte[] compiled = Compile(name, folder, sources, warn);
        _ = Directory.CreateDirectory(cache);

        // The key last: without it, a file cut short is not taken for a whole one.
        File.Delete(keyFile);
        File.WriteAllBytes(library, compiled);
        File.WriteAllText(keyFile, key);
        return compiled;
    }

    private static byte[] Compile(string name, string folder, (string Path, string Text)[] sources, Action<string> warn)
    {
        IEnumerable<SyntaxTree> trees = sources.Select(s => CSharpSyntaxTree.ParseText(SourceText.From(s.Text, Encoding.UTF8), Parsing, s.Path))
            .Prepend(CSharpSyntaxTree.ParseText(SourceText.From(GlobalUsings, Encoding.UTF8), Parsing));
        var compilation = CSharpCompilation.Create(name, trees, References.Value, Options);

        // The overrides need nothing written here: a script finds them as it runs.
        _ = CSharpGeneratorDriver.Create([new HookGenerator().AsSourceGenerator(), new GameCubeHookGenerator().AsSourceGenerator()], parseOptions: Parsing).RunGeneratorsAndUpdateCompilation(compilation, out Compilation whole, out ImmutableArray<Diagnostic> told);
        using var library = new MemoryStream();
        EmitResult result = whole.Emit(library, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.Embedded));
        Diagnostic[] errors = [.. result.Diagnostics.Concat(told).Where(d => d.Severity == DiagnosticSeverity.Error)];
        if (errors.Length > 0)
        {
            throw new ScriptException([.. errors
                .OrderBy(d => d.Location.SourceTree?.FilePath, StringComparer.Ordinal).ThenBy(d => d.Location.SourceSpan.Start)
                .Take(MostErrors).Select(d => Describe(d, folder))]);
        }

        foreach (Diagnostic warning in told.Where(d => d.Severity == DiagnosticSeverity.Warning))
        {
            warn(Describe(warning, folder));
        }

        return library.ToArray();
    }

    /// <summary>"main.cs(12,5): CS1002: ; expected".</summary>
    private static string Describe(Diagnostic error, string folder)
    {
        string text = $"{error.Id}: {error.GetMessage(CultureInfo.InvariantCulture)}";
        FileLinePositionSpan place = error.Location.GetLineSpan();
        return place.IsValid ? $"{Path.GetRelativePath(folder, place.Path)}({place.StartLinePosition.Line + 1},{place.StartLinePosition.Character + 1}): {text}" : text;
    }

    private static string ReadShared(string path)
    {
        // The editor may still have it open.
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(file);
        return reader.ReadToEnd();
    }

    /// <summary>The same only for the same files, the same library, compiler and .NET.</summary>
    private static string Key((string Path, string Text)[] sources)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (Type type in new[] { typeof(ScriptCompiler), typeof(Mod), typeof(GameClass), typeof(HookGenerator), typeof(CSharpCompilation), typeof(object) })
        {
            hash.AppendData(type.Module.ModuleVersionId.ToByteArray());
        }

        foreach ((string path, string text) in sources)
        {
            hash.AppendData(Encoding.UTF8.GetBytes($"{path.Length} {path} {text.Length} {text}"));
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static ImmutableArray<MetadataReference> FindReferences()
    {
        string framework = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        return [
            .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(p => string.Equals(Path.GetDirectoryName(p), framework, StringComparison.OrdinalIgnoreCase))
                .Select(p => MetadataReference.CreateFromFile(p)),
            MetadataReference.CreateFromFile(typeof(Mod).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(GameClass).Assembly.Location)];
    }
}
