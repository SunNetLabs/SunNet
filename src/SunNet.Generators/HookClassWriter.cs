using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SunNet.Generators;

/// <summary>Writes the class of a hook: what the game calls, and what the mod calls for the game's own function.</summary>
internal static class HookClassWriter
{
    /// <summary>Writes it.</summary>
    /// <param name="function">The game's.</param>
    /// <param name="self">The C# class the function is of.</param>
    /// <param name="name">The function as a mod names it.</param>
    /// <param name="method">The method as the log names it.</param>
    /// <param name="original">The delegate the method wants for the game's own function, or null.</param>
    /// <param name="call">Calls the method: $ stands for what it takes.</param>
    /// <param name="members">What else the call needs.</param>
    /// <returns>The text, with # for the name of the class.</returns>
    public static string Write(GameFunction function, string self, string name, string method, string? original, string call, string members)
    {
        GameWay result = function.Result;
        bool isOnObject = !function.IsStatic;
        List<string> managed = isOnObject ? [$"{self} self"] : [], given = [], taken = [], raw = [], handed = isOnObject ? [$"global::SunNet.Engine.HookValues.At<{self}>(self)"] : [];
        if (result.IsHidden)
        {
            taken.Add("nint result");
            given.Add(result.IsClass ? "global::SunNet.Engine.HookValues.Allocate(value)" : "(nint)(&value)");
        }

        if (isOnObject)
        {
            taken.Add("nint self");
            given.Add("global::SunNet.Engine.HookValues.To(self)");
        }

        string before = "", pinned = "";
        for (int i = 0; i < function.Parameters.Length; i++)
        {
            GameWay way = function.Parameters[i];
            string at = $"a{i + 1}";
            managed.Add($"{(way.IsReference ? "ref " : "")}{way.Type} {at}");
            taken.Add($"{way.Native} {at}");
            given.Add(way.ToNative(at));
            handed.Add(way.ToManaged(at));
            string first = way.Before(at);
            before += first.StartsWith("fixed") ? "" : first + " ";
            pinned += first.StartsWith("fixed") ? first + " " : "";
        }

        raw.AddRange(taken.Select(t => t.Substring(t.IndexOf(' ') + 1)));
        string returned = result.IsHidden ? "nint" : result.Native, type = result.Type;
        string native = $"delegate* unmanaged<{string.Concat(taken.Select(t => t.Substring(0, t.IndexOf(' ')) + ", "))}{returned}>";
        string invoke = $"(({native})Point.Original)";
        string rawCall = $"{(result.IsVoid ? "" : "return ")}{invoke}({string.Join(", ", raw)});{(result.IsVoid ? " return;" : "")}";
        
        // In a box: .NET 11.0.1 fails to compile a static Vector3 ahead of time.
        bool isBoxed = !type.EndsWith("*");
        string last = isBoxed ? "Last.Value" : "Last";
        string work = Return(result, last);
        string run = Return(result, call.Replace("$", string.Join(", ", (original is null ? [] : new[] { "Original" }).Concat(handed))));
        string own = result switch
        {
            { IsVoid: true } => $"{invoke}({string.Join(", ", given)});",
            { IsHidden: true, IsClass: true } => $"var value = global::SunNet.Engine.HookValues.Blank<{type}>(); _ = {invoke}({string.Join(", ", given)}); return {last} = value;",
            { IsHidden: true } => $"{type} value; _ = {invoke}({string.Join(", ", given)}); return {last} = value;",
            { NeedsPlace: true } => $"{returned} value = {invoke}({string.Join(", ", given)}); return {last} = {result.ToManaged("value")};",
            _ => $"return {last} = {result.ToManaged($"{invoke}({string.Join(", ", given)})")};",
        };

        var text = new StringBuilder();
        _ = text.Append($$"""
                private static class #
                {
                    public static global::SunNet.Engine.HookPoint Point;

            """);
        if (!result.IsVoid)
        {
            _ = text.Append(isBoxed ? $"        private static global::System.Runtime.CompilerServices.StrongBox<{type}> Last = new();\n" : $"        private static {type} Last;\n");
        }

        if (original is not null)
        {
            _ = text.Append($$"""
                        private static readonly {{original}} Original = CallOriginal;

                        private static {{type}} CallOriginal({{string.Join(", ", managed)}})
                        {
                            Point.Count();
                            {{before}}{{pinned}}{ {{own}} }
                        }

                """);
        }

        _ = text.Append(members).Append($$"""
                    public static void Install()
                    {
                        Point = global::SunNet.Engine.HookPoint.Install("{{function.Symbol}}", "{{name}}", "{{method}}", (nint)({{native}})&Called, {{taken.Count}}, global::SunNet.Engine.HookResult.{{(result.IsVoid ? "None" : returned is "float" or "double" ? "Float" : "Integer")}});
                        Point.Start();
                    }

                    [global::System.Runtime.InteropServices.UnmanagedCallersOnly]
                    private static {{returned}} Called({{string.Join(", ", taken)}})
                    {
                        if (!Point.Enter())
                        {
                            {{rawCall}}
                        }

                        int calls = Point.Calls;
                        try
                        {
                            {{run}}
                        }
                        catch (global::System.Exception e)
                        {
                            Point.Fail(e);
                            if (Point.Calls == calls)
                            {
                                {{rawCall}}
                            }

                            {{(result.IsVoid ? "" : work)}}
                        }
                    }
                }

            """);
        return text.ToString();
    }

    /// <summary>Returns a value to the game.</summary>
    private static string Return(GameWay result, string value) => result switch
    {
        { IsVoid: true } => value + ";",
        { IsHidden: true, IsClass: true } => $"global::SunNet.Engine.HookValues.Write({value}, result); return result;",
        { IsHidden: true } => $"*({result.Type}*)result = {value}; return result;",
        { GivesPlace: true } => $"var returned = {value}; return {result.ToNative("returned")};",
        _ => $"return {result.ToNative($"({value})")};",
    };
}
