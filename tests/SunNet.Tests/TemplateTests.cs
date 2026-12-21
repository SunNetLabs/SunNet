using System.Xml.Linq;

namespace SunNet.Tests;

/// <summary>The projects dotnet new sunnet-mod and sunnet-script make.</summary>
public sealed class TemplateTests
{
    [Theory]
    [InlineData("sunnet-mod", "MyMod")]
    [InlineData("sunnet-script", "MyScript")]
    public void ItUsesTheVersionPackedWithIt(string folder, string project)
    {
        XElement build = XElement.Load(Path.Combine(Repository.Root, "Directory.Build.props"));
        XElement template = XElement.Load(Path.Combine(Repository.Root, "templates", folder, $"{project}.csproj"));
        string version = $"{build.Descendants("VersionPrefix").Single().Value}-{build.Descendants("VersionSuffix").Single().Value}";
        Assert.Equal(version, template.Descendants("PackageReference").Single(p => (string?)p.Attribute("Include") == "SunNet").Attribute("Version")?.Value);
    }
}
