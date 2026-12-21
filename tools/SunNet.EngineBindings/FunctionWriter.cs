using System.Text;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>Writes the C# that calls a function of the game, and the one the game calls for an override.</summary>
internal sealed class FunctionWriter(TypeMap types)
{
    /// <summary>What a mod writes to call it, or null when C# cannot.</summary>
    public string? Signature(MethodModel method, out string key)
    {
        key = "";
        if (Pass(method) is not { } parameters)
        {
            return null;
        }

        key = string.Join(", ", parameters.Select(p => p.Way.Modifier + p.Way.Type));
        return string.Join(", ", parameters.Select(p => $"{p.Way.Modifier}{p.Way.Type} {p.Name}"));
    }

    /// <summary>The body of a function that calls the one at an address.</summary>
    /// <param name="method">The game's.</param>
    /// <param name="address">The C# that finds it.</param>
    /// <param name="self">The object, or null for a function on none.</param>
    /// <param name="inConstructor">The object is not made yet.</param>
    public string? Body(MethodModel method, string address, string? self, bool inConstructor = false)
    {
        Passing? result = inConstructor ? new Passing("void", "void", "", "$") : types.Return(method.Returns);
        if (result is null || Pass(method) is not { } parameters)
        {
            return null;
        }

        bool isClass = result.Type.StartsWith("global::", StringComparison.Ordinal);
        List<string> given = [], taken = [];
        if (result.IsHidden)
        {
            taken.Add("nint");
            given.Add(isClass ? "result_.AllocateValue()" : "(nint)(&result_)");
        }

        if (self is not null)
        {
            taken.Add("nint");
            given.Add(self);
        }

        taken.AddRange(parameters.Select(p => p.Way.Native));
        given.AddRange(parameters.Select(p => Put(p.Way.ToNative, p.Name)));
        taken.Add(result.IsHidden ? "nint" : result.Native);
        string call = $"((delegate* unmanaged<{string.Join(", ", taken)}>){address})({string.Join(", ", given)})";
        var body = new StringBuilder("{ ");
        foreach ((string name, Passing way) in parameters.OrderBy(p => p.Way.Before.StartsWith("fixed", StringComparison.Ordinal)))
        {
            _ = body.Append(way.Before.Length > 0 ? Put(way.Before, name) + " " : "");
        }

        _ = body.Append("{ ");
        _ = result switch
        {
            { Type: "void" } => body.Append(call).Append(';'),
            { IsHidden: true } when isClass => body.Append($"var result_ = Blank<{result.Type}>(); _ = {call}; return result_;"),
            { IsHidden: true } => body.Append($"{result.Type} result_; _ = {call}; return result_;"),
            _ when result.ToManaged.Contains("&$", StringComparison.Ordinal) => body.Append($"{result.Native} result_ = {call}; return {Put(result.ToManaged, "result_")};"),
            _ => body.Append($"return {Put(result.ToManaged, call)};"),
        };
        return body.Append(" } }").ToString();
    }

    /// <summary>The function the game calls: it calls the C# one on the object of the mod's class.</summary>
    /// <param name="method">The game's.</param>
    /// <param name="type">The C# class.</param>
    /// <param name="name">The C# function.</param>
    /// <param name="thunk">The name of what the game calls.</param>
    /// <param name="address">How it is written as an address.</param>
    public string Thunk(MethodModel method, string type, string name, string thunk, out string address)
    {
        Passing result = types.Return(method.Returns)!;
        List<(string Name, Passing Way)> parameters = Pass(method)!;
        List<string> taken = ["nint self_", .. parameters.Select(p => $"{p.Way.Native} {p.Name}")];
        if (result.IsHidden)
        {
            taken.Insert(0, "nint result_");
        }

        string returns = result.IsHidden ? "nint" : result.Native;
        address = $"(nint)(delegate* unmanaged<{string.Join(", ", taken.Select(t => t[..t.IndexOf(' ', StringComparison.Ordinal)]))}, {returns}>)&{thunk}";
        string call = $"Called<{type}>(self_).{name}({string.Join(", ", parameters.Select(p => p.Way.Modifier + (p.Way.Modifier.Length > 0 ? Put(p.Way.ToManaged, p.Name)[4..] : Put(p.Way.ToManaged, p.Name))))})";
        string work = result switch
        {
            { Type: "void" } => call + ";",
            { IsHidden: true } when result.Type.StartsWith("global::", StringComparison.Ordinal) => $"{call}.CopyTo((byte*)result_); return result_;",
            { IsHidden: true } => $"*({result.Type}*)result_ = {call}; return result_;",
            _ when result.ToNative.Contains("&$", StringComparison.Ordinal) => $"var returned_ = {call}; return {Put(result.ToNative, "returned_")};",
            _ => $"return {Put(result.ToNative, call)};",
        };
        string failed = result.Type == "void" ? "" : result.IsHidden ? " return result_;" : " return default;";
        return $"[UnmanagedCallersOnly] private static {returns} {thunk}({string.Join(", ", taken)}) {{ try {{ {work} }} catch (Exception e_) {{ Failed(self_, \"{method.Name}\", e_);{failed} }} }}";
    }

    public string? ReturnType(MethodModel method) => types.Return(method.Returns)?.Type;

    /// <summary>The parameters, or null when C# cannot give one.</summary>
    public List<(string Name, Passing Way)>? Pass(MethodModel method)
    {
        var all = new List<(string, Passing)>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (ParameterModel parameter in method.Parameters)
        {
            if (types.Parameter(parameter.Type) is not { } way)
            {
                return null;
            }

            string name = Names.IsIdentifier(parameter.Name) ? Names.Safe(parameter.Name) : $"a{all.Count + 1}";
            all.Add((names.Add(name) ? name : $"{name}{all.Count + 1}", way));
        }

        return all;
    }

    private static string Put(string text, string name) => text.Replace("$", name, StringComparison.Ordinal);
}
