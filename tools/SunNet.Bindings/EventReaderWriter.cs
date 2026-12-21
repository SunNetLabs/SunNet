using System.Text;

namespace SunNet.Bindings;

/// <summary>Writes, for the smoke mod, a handler of every event that reads all it is told.</summary>
internal static class EventReaderWriter
{
    public static string Write(HeaderModel model)
    {
        var text = new StringBuilder(Naming.FileHeader("namespace SunNet.SmokeMod;"));
        text.Append("\n/// <summary>Subscribes to every event and reads every property of each.</summary>\ninternal static class EveryEvent\n{\n    public static void Subscribe()\n    {\n");
        foreach (EventSpec spec in EventCatalog.All)
        {
            IEnumerable<string> read = EventProperty.Of(spec, model).Select(p => $"e.{p.Name}{(p.Type.StartsWith("System.Span", StringComparison.Ordinal) ? "[0]" : "")}");
            text.Append($"        Events.{spec.Name} += e => Seen.Add(EventId.{spec.Name}, $\"{string.Join(' ', read.Select(r => $"{{{r}}}"))}\");\n");
        }

        return text.Append("    }\n}\n").ToString();
    }
}
