using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SunNet.Engine;
using SunNet.Generators;

namespace SunNet.Tests;

/// <summary>The methods of a mod with [GameCubeHook] can be called by the game, and those that cannot are told why.</summary>
public sealed class GameCubeHookGeneratorTests
{
    private const string Begin = "using System; using System.Numerics; using SunNet; using SunNet.Engine; public unsafe class Mine : Mod { protected override void OnLoad() { } ";

    [Theory]
    [InlineData("[GameCubeHook(0x80254534)] private void H([Register(30)] TMario mario) { } }", "delegate* unmanaged<void>", "HookValues.At<global::SunNet.Engine.TMario>(((nint)global::SunNet.Engine.GameCubePatch.Register(30)))")]
    [InlineData("[GameCubeHook(0x80254534)] private uint H(TMario mario, uint status, uint arg) => 0; }", "delegate* unmanaged<nint, uint, uint, uint>", "return default;")]
    [InlineData("[GameCubeHook(0x80254534)] internal static bool H(TMario mario) => true; }", "delegate* unmanaged<nint, byte>", "? 1 : 0")]
    [InlineData("[GameCubeHook(0x80254534)] internal static TMario H(float a, TMario mario, float b) => mario; }", "delegate* unmanaged<float, nint, float, nint>", "return a2;")]
    [InlineData("[GameCubeHook(0x80254534)] private float H(int* a, nint b, [Register(4)] uint c) => 0; }", "delegate* unmanaged<nint, nint, float>", "((uint)global::SunNet.Engine.GameCubePatch.Register(4))")]
    public void HooksAreWritten(string source, string native, string part)
    {
        (string? written, string[] told) = Run(Begin + source);
        Assert.Empty(told);
        Assert.Contains("GameCubePoint.Install(0x80254534, \"Mine.H\", ", written, StringComparison.Ordinal);
        Assert.Contains(native, written, StringComparison.Ordinal);
        Assert.Contains(part, written, StringComparison.Ordinal);
    }

    [Fact]
    public void OneMethodServesSeveralPlaces()
    {
        (string? written, string[] told) = Run(Begin + "[GameCubeHook(0x80000004), GameCubeHook(0x80000008)] void H(float speed) { } }");
        Assert.Empty(told);
        Assert.Contains("Points[0] = global::SunNet.Engine.GameCubePoint.Install(0x80000004, ", written, StringComparison.Ordinal);
        Assert.Contains("Points[1] = global::SunNet.Engine.GameCubePoint.Install(0x80000008, ", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[GameCubeHook(0x80254534)] void H(string text) { } }", "SUNNET010: H: it cannot take text: ")]
    [InlineData("[GameCubeHook(0x80254534)] void H(ref int number) { } }", "SUNNET010: H: it cannot take number: ")]
    [InlineData("[GameCubeHook(0x80254534)] void H([Register(32)] int number) { } }", "SUNNET010: H: number cannot come from a register: ")]
    [InlineData("[GameCubeHook(0x80254534)] void H([Register(3)] float number) { } }", "SUNNET010: H: number cannot come from a register: ")]
    [InlineData("[GameCubeHook(0x80254534)] Vector3 H() => default; }", "SUNNET010: H: it cannot return System.Numerics.Vector3")]
    [InlineData("[GameCubeHook(0x80254534)] void H<T>() { } }", "SUNNET010: H: it must not be generic")]
    [InlineData("} class Other { [GameCubeHook(0x80254534)] void H() { } }", "SUNNET007: H: it must be static, or a method of the mod's own class")]
    public void OthersAreRefused(string source, string expected)
    {
        (string? written, string[] told) = Run(Begin + source);
        Assert.Null(written);
        Assert.StartsWith(expected, Assert.Single(told), StringComparison.Ordinal);
    }

    private static (string? Written, string[] Told) Run(string source)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        IEnumerable<MetadataReference> references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(Mod).Assembly.Location).Append(typeof(GameClass).Assembly.Location).Distinct().Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("mod", [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellation)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new GameCubeHookGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, cancellation);
        Assert.Empty(output.GetDiagnostics(cancellation).Where(d => d.Severity == DiagnosticSeverity.Error).Take(10));
        return (driver.GetRunResult().GeneratedTrees.SingleOrDefault()?.ToString(), [.. diagnostics.Select(d => $"{d.Id}: {d.GetMessage(CultureInfo.InvariantCulture)}")]);
    }
}
