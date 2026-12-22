namespace SunNet.Bindings;

/// <summary>A property of an event, read from a field of its payload.</summary>
internal sealed record EventProperty(string Name, string Type, string Getter, string? Setter, string Doc)
{
    public static IEnumerable<EventProperty> Of(EventSpec spec, HeaderModel model)
    {
        if (spec.Payload is null)
        {
            return [];
        }

        CStruct payload = model.Structs.FirstOrDefault(s => s.Name == spec.Payload) ?? throw new BindingException($"no struct {spec.Payload}");
        return spec.Changeable.FirstOrDefault(c => payload.Fields.All(f => f.Name != c)) is { } unknown
            ? throw new BindingException($"{spec.Payload} has no field {unknown}")
            : payload.Fields.Select(f => Of(spec, f, model));
    }

    private static EventProperty Of(EventSpec spec, CField field, HeaderModel model)
    {
        string key = $"{spec.Payload}.{field.Name}";
        string native = Naming.Pascal(field.Name);
        string[] told = EventCatalog.Fields.TryGetValue(key, out string? entry) ? entry.Split(' ') : [];
        string name = told.Length == 2 ? told[1] : native;
        string value = $"Data->{native}";
        bool changeable = spec.Changeable.Contains(field.Name);
        (string type, string getter, string setter) = (told is [] or ["=", ..] ? null : told[0], field.Type) switch
        {
            (null, "SmsObject") => ("GameObject", $"new({value})", "value.Address"),
            (_, "const char *") when changeable => ("string?", $"NativeText.Read({value})", "NativeText.Keep(value)"),
            (_, "const char *") => ("string", $"NativeText.Read({value}) ?? \"\"", ""),
            (_, "SmsPadStatus *") => ("System.Span<PadStatus>", $"new({value}, 4)", ""),
            (_, "SmsWaterDrop") => ("ref WaterDrop", $"ref {value}", ""),
            (_, "float[3][4]") => ("System.Numerics.Matrix4x4", $"NativeMatrix.Read({value})", ""),
            ("bool", _) => ("bool", $"{value} != 0", "value ? 1 : 0"),
            ({ } other, _) => (other, $"({other}){value}", $"({TypeMap.Map(field.Type, model)})value"),
            _ => (TypeMap.Map(field.Type, model), value, "value"),
        };
        string? with = EventCatalog.SetWith.GetValueOrDefault(key);
        if (EventCatalog.CameWith.TryGetValue(key, out string? table))
        {
            getter = $"NativeApi.Table->{table} is null ? default : {getter}";
            with = $"NativeApi.Need(NativeApi.Table->{table}); {with}".TrimEnd();
        }

        // What comes with a field is done first: it may refuse it.
        string? body = !changeable ? null : with is null ? $"set => {value} = {setter};" : $"set {{ {with} {value} = {setter}; }}";
        return new EventProperty(name, type, getter, body, EventCatalog.Docs.GetValueOrDefault(key, field.Doc));
    }
}
