using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SunNet.Engine;
using SunNet.Generators;

namespace SunNet.Tests;

/// <summary>The methods of a mod with [Hook] become hooks as it is built, and those that cannot are told why.</summary>
public sealed class HookGeneratorTests
{
    private const string Begin = "using System; using System.Numerics; using SunNet; using SunNet.Engine; public class Mine : Mod { protected override void OnLoad() { } ";

    [Theory]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] private void H(Action<TMario> original, TMario mario) => original(mario); }")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] public void H(TMario mario) { } }")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] protected static void H(Action<TMario> original, TMario mario) { } }")]
    [InlineData("} static class Other { [Hook(typeof(TMario), \"checkThrowObject\")] internal static void H(TMario mario) { } }")]
    [InlineData("} class Other { [Hook(typeof(TMario), \"checkThrowObject\")] static void H(TMario mario) { } }")]
    public void HooksAreWritten(string source)
    {
        (string? written, string[] told) = Run(Begin + source);
        Assert.Empty(told);
        Assert.Contains("HookPoint.Install(\"_ZN6TMario16checkThrowObjectEv\", \"TMario.checkThrowObject\", ", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[Hook(typeof(TMario), \"ascend\")] int H(TMario mario) => 0; }", "SUNNET008: The game's compiler put copies of TMario.ascend inside of functions that call it, and the hook does not run there. There are 2: TMario.descend, TMario.hangJumping.")]
    public void WarningsAreTold(string source, string expected)
    {
        (string? written, string[] told) = Run(Begin + source);
        Assert.NotNull(written);
        Assert.Equal(expected, Assert.Single(told));
    }

    [Theory]
    [InlineData("[Hook(typeof(TMario), \"nothing\")] void H(TMario mario) { } }", "SUNNET005: The game has no function TMario.nothing that can be hooked")]
    [InlineData("[Hook(typeof(TCoinRed), \"makeObjAppeared\")] void H(TCoinRed coin) { } }", "SUNNET005: TCoinRed has no makeObjAppeared of its own: hook the one of ")]
    [InlineData("[Hook(typeof(string), \"Trim\")] void H(string text) { } }", "SUNNET005: ")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] void H() { } }", "SUNNET006: H does not fit TMario.checkThrowObject: write void H(Action<TMario> original, TMario self)")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] void H(Action original, TMario mario) { } }", "SUNNET006: ")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] int H(TMario mario) => 1; }", "SUNNET006: ")]
    [InlineData("[Hook(typeof(TMario), \"checkThrowObject\")] void H<T>(TMario mario) { } }", "SUNNET006: ")]
    [InlineData("} class Other { [Hook(typeof(TMario), \"checkThrowObject\")] void H(TMario mario) { } }", "SUNNET007: H: it must be static, or a method of the mod's own class")]
    [InlineData("} static class Other { [Hook(typeof(TMario), \"checkThrowObject\")] static void H(TMario mario) { } }", "SUNNET007: H: in a static class it must be internal or public")]
    [InlineData("class Other { [Hook(typeof(TMario), \"checkThrowObject\")] static void H(TMario mario) { } } }", "SUNNET007: H: Other must be public or internal, and not generic")]
    public void OthersAreRefused(string source, string expected)
    {
        (string? written, string[] told) = Run(Begin + source);
        Assert.Null(written);
        Assert.StartsWith(expected, Assert.Single(told), StringComparison.Ordinal);
    }

    /// <summary>The C# of all kinds of parameters and results there are. It also shows that what SUNNET006 says to write is right.</summary>
    [Fact]
    public void EveryFunctionCanBeHooked()
    {
        List<GameWay> ways = GameWay.ReadAll(typeof(GameClass).Assembly.GetCustomAttribute<GameTypesAttribute>()!.List);
        var source = new StringBuilder("using System; using System.Numerics; using SunNet.Engine; public static unsafe class All {\n");
        int count = 0;
        HashSet<string> kinds = [];
        foreach (Type type in typeof(GameClass).Assembly.GetExportedTypes())
        {
            if (type.GetCustomAttribute<GameFunctionsAttribute>() is not { } list)
            {
                continue;
            }

            string self = "global::" + type.FullName!.Replace('+', '.');
            foreach (GameFunction function in GameFunction.ReadAll(list.List, ways))
            {
                // One is enough of those that differ in nothing the generator looks at.
                IEnumerable<string> own = function.Parameters.Select(p => p.Type + p.IsReference).Append("returns " + function.Result.Type).Append($"{function.Parameters.Length} {function.IsStatic}");
                if (own.Count(kinds.Add) > 0)
                {
                    string name = $"H{++count}", method = HookGenerator.Describe(name, function, self);
                    int custom = method.IndexOf(" (with ", StringComparison.Ordinal);
                    if (custom >= 0)
                    {
                        int last = method.IndexOf(";)", StringComparison.Ordinal);
                        string written = method[(custom + 7)..(last + 1)];
                        _ = source.Append("public " + written.Replace("MyDelegate", "D" + name, StringComparison.Ordinal) + "\n");
                        method = method[..custom].Replace("MyDelegate", "D" + name, StringComparison.Ordinal) + method[(last + 2)..];
                    }

                    _ = source.Append(CultureInfo.InvariantCulture, $"[Hook(typeof({self}), \"{function.Name}\")] internal static {method} => {(function.Result.IsVoid ? "_ = 0" : "throw new Exception()")};\n");
                }
            }
        }

        (string? all, string[] told) = Run(source.Append('}').ToString());
        Assert.All(told, t => Assert.True(t.StartsWith("SUNNET008", StringComparison.Ordinal) || t.StartsWith("SUNNET009", StringComparison.Ordinal), t));
        Assert.True(count > 500);
        Assert.Equal(count, all!.Split("private static class Hook").Length - 1);
    }

    private static (string? Written, string[] Told) Run(string source)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        IEnumerable<MetadataReference> references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(Mod).Assembly.Location).Append(typeof(GameClass).Assembly.Location).Distinct().Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("mod", [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellation)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new HookGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, cancellation);
        Assert.Empty(output.GetDiagnostics(cancellation).Where(d => d.Severity == DiagnosticSeverity.Error).Take(10));
        return (driver.GetRunResult().GeneratedTrees.SingleOrDefault()?.ToString(), [.. diagnostics.Select(d => $"{d.Id}: {d.GetMessage(CultureInfo.InvariantCulture)}")]);
    }
}
