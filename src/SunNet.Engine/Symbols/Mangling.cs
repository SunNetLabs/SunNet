using System.Globalization;

namespace SunNet.Engine.Symbols;

/// <summary>The names the compiler gives classes for the linker.</summary>
internal static class Mangling
{
    /// <summary>The name of a class as its objects carry it, "10TLiveActor" or "N6JDrama6TActorE", or null when no function of its shows it.</summary>
    public static string? Find(ClassModel model)
    {
        foreach (MethodModel method in model.Methods)
        {
            // _ZN [K] class name E parameters
            if (!method.Symbol.StartsWith("_ZN", StringComparison.Ordinal))
            {
                continue;
            }

            string name = method.Symbol[3..].TrimStart('K');
            string end = method.Symbol.Contains("C4E", StringComparison.Ordinal) ? "C4E" : method.Symbol.Contains("D4E", StringComparison.Ordinal) ? "D4E"
                : string.Create(CultureInfo.InvariantCulture, $"{method.Name.Length}{method.Name}E");
            int at = name.IndexOf(end, StringComparison.Ordinal);
            if (at > 0)
            {
                return model.Name.Split('<')[0].Contains("::", StringComparison.Ordinal) ? $"N{name[..at]}E" : name[..at];
            }
        }

        return null;
    }
}
