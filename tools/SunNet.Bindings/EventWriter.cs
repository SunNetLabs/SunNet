using System.Text;

namespace SunNet.Bindings;

/// <summary>Writes one type per event, and the Events class that lists them.</summary>
internal static class EventWriter
{
    public static string Write(HeaderModel model)
    {
        string[] declared = [.. model.Constants.Values.Where(c => c.Name.StartsWith("SMS_EV_", StringComparison.Ordinal) && c.Name != "SMS_EV_CUSTOM_BASE").Select(c => c.Name[7..])];
        if (declared.Except(EventCatalog.All.Select(e => e.Id)).FirstOrDefault() is { } missing)
        {
            throw new BindingException($"SMS_EV_{missing} is not in {nameof(EventCatalog)}");
        }

        if (EventCatalog.Fields.Keys.FirstOrDefault(k => !model.Structs.Any(s => s.Fields.Any(f => $"{s.Name}.{f.Name}" == k))) is { } stale)
        {
            throw new BindingException($"{stale} is not a field of the header");
        }

        var text = new StringBuilder(Naming.FileHeader("using SunNet.Hosting;\nusing SunNet.Native;\n\nnamespace SunNet;"));
        text.Append("\n/// <summary>The events of the game. Add a handler with +=, or with Subscribe to choose its place among those of every mod.</summary>\n");
        text.Append("public static partial class Events\n{\n");
        foreach (EventSpec spec in EventCatalog.All)
        {
            text.Append(Naming.Doc(Doc(spec, model), "    "));
            text.Append($"    public static event GameEventHandler<{spec.Name}Event> {spec.Name}\n    {{\n");
            text.Append($"        add => EventHandlers<{spec.Name}Event>.Add(value);\n        remove => EventHandlers<{spec.Name}Event>.Remove(value);\n    }}\n\n");
        }

        text.Length--;
        text.Append("}\n");
        foreach (EventSpec spec in EventCatalog.All)
        {
            Append(text, spec, model);
        }

        return text.ToString();
    }

    private static string Doc(EventSpec spec, HeaderModel model) => model.Translate(model.Constants["SMS_EV_" + spec.Id].Doc);

    private static void Append(StringBuilder text, EventSpec spec, HeaderModel model)
    {
        string name = spec.Name + "Event";
        text.Append($"\n/// <summary>What a handler of <see cref=\"Events.{spec.Name}\"/> is told. Good for the call only.</summary>\n");
        text.Append($"public readonly unsafe ref struct {name} : IGameEvent<{name}>\n{{\n    private readonly EventContext* _context;\n\n");
        text.Append($"    private {name}(EventContext* context) => _context = context;\n\n");
        text.Append($"    static EventId IGameEvent<{name}>.Id => EventId.{spec.Name};\n\n");
        if (spec.Answer != EventAnswer.None)
        {
            text.Append("    /// <summary>An earlier handler refused it.</summary>\n    public bool IsCancelled => _context->Event->Cancelled != 0;\n\n");
            text.Append("    /// <summary>The id of the mod that refused it, or null.</summary>\n    public string? CancelledBy => NativeText.Read(_context->Event->CancelledBy);\n\n");
        }

        foreach (EventProperty property in EventProperty.Of(spec, model))
        {
            text.Append(Naming.Doc(property.Doc.Length > 0 ? model.Translate(property.Doc) : $"{property.Name}.", "    "));
            text.Append($"    public {property.Type} {property.Name}");
            text.Append(property.Setter is null ? $" => {property.Getter};\n\n" : $"\n    {{\n        get => {property.Getter};\n        {property.Setter}\n    }}\n\n");
        }

        if (spec.Payload is not null)
        {
            text.Append($"    private {spec.Payload}* Data => ({spec.Payload}*)_context->Event->Data;\n\n");
        }

        text.Append(spec.Answer switch
        {
            EventAnswer.Cancel => "    /// <summary>Keeps it from happening.</summary>\n    public void Cancel() => _context->Answer = SmsConstants.Cancel;\n\n",
            EventAnswer.Consume => "    /// <summary>Takes it: neither later handlers nor the game act on it.</summary>\n    public void Consume() => _context->Answer = SmsConstants.Cancel;\n\n",
            _ => "",
        });
        text.Append($"    static {name} IGameEvent<{name}>.Create(EventContext* context) => new(context);\n}}\n");
    }
}
