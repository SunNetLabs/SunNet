using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SunNet.Engine;
using SunNet.Generators;

namespace SunNet.Tests;

/// <summary>What the classes of a mod override of the game's is noted as it is built.</summary>
public sealed class OverrideGeneratorTests
{
    private const string Perform = "public override void perform(uint cue, SunNet.Engine.JDrama.TGraphics graphics) { }";

    [Theory]
    [InlineData("class Mine() : SunNet.Engine.TCoin(\"mine\") { " + Perform + " public override string ToString() => \"\"; public void Own() { } }", "typeof(global::Mine), \"perform\")")]
    [InlineData("namespace A { class Outer { internal class Mine() : SunNet.Engine.TCoin(\"mine\"); } }", "typeof(global::A.Outer.Mine))")]
    [InlineData("abstract class First() : SunNet.Engine.TCoin(\"mine\") { " + Perform + " } class Mine : First { public override void loadAfter() { } }", "typeof(global::Mine), \"loadAfter\", \"perform\")")]
    public void OverridesAreNoted(string source, string expected)
    {
        (string? written, string? diagnostic) = Run(source);
        Assert.Null(diagnostic);
        Assert.Contains($"Overrides.Note({expected};", written, StringComparison.Ordinal);
        Assert.Single(written!.Split('\n'), l => l.Contains("Overrides.Note(", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("class Mine { public override string ToString() => \"\"; }", null)]
    [InlineData("class Outer { private class Mine() : SunNet.Engine.TCoin(\"mine\"); }", "SUNNET004")]
    [InlineData("class Mine<T>() : SunNet.Engine.TCoin(\"mine\");", "SUNNET004")]
    public void OthersAreNot(string source, string? expected)
    {
        (string? written, string? diagnostic) = Run(source);
        Assert.Equal(expected, diagnostic);
        Assert.Null(written);
    }

    private static (string? Written, string? Diagnostic) Run(string source)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        IEnumerable<MetadataReference> references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(Mod).Assembly.Location).Append(typeof(GameClass).Assembly.Location).Distinct().Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("mod", [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellation)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new OverrideGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, cancellation);
        Assert.Empty(output.GetDiagnostics(cancellation).Where(d => d.Severity == DiagnosticSeverity.Error));
        return (driver.GetRunResult().GeneratedTrees.SingleOrDefault()?.ToString(), diagnostics.SingleOrDefault()?.Id);
    }
}
