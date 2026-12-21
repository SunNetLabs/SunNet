using System.Reflection;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>Every function of the game's mod API is used by the library: a new version of the header cannot leave one out unseen.</summary>
public sealed class CoverageTests
{
    // For the host of the scripts, still to come, and two places the game leaves empty.
    private static readonly string[] LeftOut = ["Core->HostRuntime", "HeldFludd->Unused1", "HeldFludd->Unused2"];

    [Fact]
    public void EveryFunctionIsUsed()
    {
        string sources = string.Concat(Directory
            .EnumerateFiles(Path.Combine(Root(), "src", "SunNet"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".g.cs", StringComparison.Ordinal))
            .Select(File.ReadAllText));
        string[] functions = [.. typeof(SmsApi).GetFields()
            .Where(f => f.FieldType.IsPointer)
            .SelectMany(table => table.FieldType.GetElementType()!.GetFields()
                .Where(f => f.FieldType.IsFunctionPointer)
                .Select(f => $"{table.Name}->{f.Name}"))];
        Assert.Equal(196, functions.Length);
        Assert.Equal(LeftOut, functions.Where(f => !sources.Contains($"->{f}(", StringComparison.Ordinal)));
    }

    private static string Root()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "SunNet.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return folder ?? throw new DirectoryNotFoundException("The tests do not run in the repository.");
    }
}
