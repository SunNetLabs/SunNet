using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using SunNet.Generators;

namespace SunNet.Tests;

/// <summary>The entry points are written for the one mod of a project.</summary>
public sealed class EntryPointGeneratorTests
{
    private const string One = "namespace A { public partial class One : SunNet.Mod { protected override void OnLoad() { } } public partial class One : SunNet.Mod { } }";

    [Theory]
    [InlineData(One, null)]
    [InlineData("class Other { }", "SUNNET002")]
    [InlineData("abstract class Shared : SunNet.Mod { }", "SUNNET002")]
    [InlineData(One + " class Two : A.One { }", "SUNNET001")]
    [InlineData("class Asks(int x) : SunNet.Mod { protected override void OnLoad() => System.Console.Write(x); }", "SUNNET003")]
    [InlineData("class Outer { private class Hidden : SunNet.Mod { protected override void OnLoad() { } } }", "SUNNET003")]
    public void OneModGetsEntryPoints(string source, string? diagnostic)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        IEnumerable<MetadataReference> references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(Mod).Assembly.Location).Distinct().Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("mod", [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellation)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new EntryPointGenerator().AsSourceGenerator()], optionsProvider: new NativeModOptions());
        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, cancellation);

        Assert.Equal(diagnostic, diagnostics.SingleOrDefault()?.Id);
        Assert.Empty(output.GetDiagnostics(cancellation).Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.Equal(diagnostic is null ? 2 : 1, output.SyntaxTrees.Count());
    }

    private sealed class NativeModOptions : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options();

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Options : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, out string value)
            {
                value = "true";
                return key == "build_property.SunNetNativeMod";
            }
        }
    }
}
