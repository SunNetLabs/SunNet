using System.Diagnostics;
using System.Reflection;
using SunNet.Hosting;
using SunNet.Native;
using SunNet.Scripting;

namespace SunNet.Tests;

/// <summary>Scripts compiled, run, and loaded again as their files change.</summary>
[Collection("The one game")]
public sealed class ScriptTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("sunnet-script").FullName;
    private readonly string _folder;
    private readonly string _cache;
    private readonly List<string> _told = [];

    public ScriptTests()
    {
        _folder = Directory.CreateDirectory(Path.Combine(_root, "script")).FullName;
        _cache = Path.Combine(_root, "cache");
        FakeGame.ScriptFolder = _folder;
        FakeGame.DataFolder = _root;
    }

    public void Dispose()
    {
        ModRuntime.Unload();
        Directory.Delete(_root, true);
    }

    [Fact]
    public void ErrorsNameTheirFileAndPlace()
    {
        Write("main.cs", Mod("Log.Info(\"fine\");"));
        Write("inner/Other.cs", "class Other\n{\n    int Wrong() => \"text\";\n}");
        Write("obj/Left.cs", "nothing to compile");
        ScriptException error = Assert.Throws<ScriptException>(() => ScriptCompiler.Compile("test", _folder, _cache, _told.Add));
        Assert.Equal([$"{Path.Combine("inner", "Other.cs")}(3,20): CS0029: Cannot implicitly convert type 'string' to 'int'"], error.Errors);
    }

    [Fact]
    public void TheSameFilesAreCompiledOnce()
    {
        Write("main.cs", Mod("Log.Info(\"one\");"));
        byte[] first = ScriptCompiler.Compile("test", _folder, _cache, _told.Add);
        File.WriteAllBytes(Path.Combine(_cache, "test.dll"), [1, 2, 3]);
        Assert.Equal([1, 2, 3], ScriptCompiler.Compile("test", _folder, _cache, _told.Add));
        Write("main.cs", Mod("Log.Info(\"two\");"));
        Assert.True(ScriptCompiler.Compile("test", _folder, _cache, _told.Add).Length > first.Length / 2);
    }

    [Theory]
    [InlineData("class Nothing;", "No class derives from Mod")]
    [InlineData("class A : Mod { protected override void OnLoad() { } } class B : A;", "but A, B derive from Mod")]
    [InlineData("class A(int x) : Mod { protected override void OnLoad() => Log.Info($\"{x}\"); }", "A needs a public constructor")]
    public void AScriptIsOneMod(string source, string expected)
    {
        Write("main.cs", source);
        ScriptException error = Assert.Throws<ScriptException>(() => ScriptVersion.Open("test", ScriptCompiler.Compile("test", _folder, _cache, _told.Add)));
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheHooksOfAScriptAreWritten()
    {
        const string Hook = "using SunNet.Engine; class A : Mod { protected override void OnLoad() { } [Hook(typeof(TMario), \"$\")] private int H(TMario mario) => 1; }";
        Write("main.cs", Hook.Replace("$", "ascend", StringComparison.Ordinal));
        byte[] library = ScriptCompiler.Compile("test", _folder, _cache, _told.Add);
        Assert.StartsWith("main.cs(1,120): SUNNET008: The game's compiler put copies of TMario.ascend", Assert.Single(_told), StringComparison.Ordinal);
        Assert.NotNull(Assembly.Load(library).GetType("SunNetHooks"));

        Write("main.cs", Hook.Replace("$", "ascent", StringComparison.Ordinal));
        ScriptException error = Assert.Throws<ScriptException>(() => ScriptCompiler.Compile("test", _folder, _cache, _told.Add));
        Assert.StartsWith("main.cs(1,120): SUNNET005: The game has no function TMario.ascent", Assert.Single(error.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public unsafe void AnEditIsLoadedAndAnErrorKeepsWhatRan()
    {
        Assert.Equal(0, FakeGame.Load(new ScriptingMod()));
        Write("main.cs", Mod("Events.PlayerDamage += e => e.Amount = 1;"));
        Assert.Equal(0, FakeGame.StartScript());
        Assert.Equal(1, Hurt());

        Write("main.cs", Mod("Events.PlayerDamage += e => e.Amount = ;"));
        FramesUntil("The version before these errors goes on.");
        Assert.Contains(FakeGame.Lines, l => l.StartsWith("Error: main.cs(", StringComparison.Ordinal));
        Assert.Equal(1, Hurt());

        Write("main.cs", Mod("Events.PlayerDamage += e => e.Amount = 2;"));
        FramesUntil("Loaded again");
        Assert.Equal(2, Hurt());

        FakeGame.StopScript();
        Assert.Equal(9, Hurt());
    }

    [Fact]
    public void AScriptWithErrorsRunsOnceTheyAreCorrected()
    {
        Assert.Equal(0, FakeGame.Load(new ScriptingMod()));
        Write("main.cs", "class");
        Assert.Equal(0, FakeGame.StartScript());
        Write("main.cs", Mod("Log.Info(\"here\");"));
        FramesUntil("Info: here");
        FakeGame.StopScript();
    }

    private static string Mod(string load) => $"public sealed class Test : Mod {{ protected override void OnLoad() {{ {load} }} }}";

    private static unsafe float Hurt()
    {
        var damage = new SmsEvDamage { Amount = 9 };
        _ = FakeGame.Send(EventId.PlayerDamage, &damage);
        return damage.Amount;
    }

    private static unsafe void FramesUntil(string line)
    {
        long start = Stopwatch.GetTimestamp();
        while (!FakeGame.Lines.Any(l => l.Contains(line, StringComparison.Ordinal)))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(30), $"Never logged: {line}");
            var frame = default(SmsEvFrame);
            _ = FakeGame.Send(EventId.Frame, &frame);
            Thread.Sleep(10);
        }
    }

    private void Write(string name, string text)
    {
        string path = Path.Combine(_folder, name);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
