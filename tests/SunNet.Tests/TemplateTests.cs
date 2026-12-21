using System.Xml.Linq;

namespace SunNet.Tests;

/// <summary>The project dotnet new sunnet-mod makes.</summary>
public sealed class TemplateTests
{
    [Fact]
    public void ItUsesTheVersionPackedWithIt()
    {
        XElement build = XElement.Load(Path.Combine(Repository.Root, "Directory.Build.props"));
        XElement template = XElement.Load(Path.Combine(Repository.Root, "templates", "sunnet-mod", "MyMod.csproj"));
        string version = $"{build.Descendants("VersionPrefix").Single().Value}-{build.Descendants("VersionSuffix").Single().Value}";
        Assert.Equal(version, template.Descendants("PackageReference").Single(p => (string?)p.Attribute("Include") == "SunNet").Attribute("Version")?.Value);
    }
}
