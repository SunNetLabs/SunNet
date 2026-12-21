using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SunNet.Generators;

/// <summary>A function of the game that may be hooked: a line of SunNet.Engine's GameFunctions.</summary>
internal sealed class GameFunction
{
    private GameFunction(string line, List<GameWay> ways)
    {
        string[] parts = line.Split('\t');
        (Name, Symbol, IsStatic, Shared, Copies) = (parts[0], parts[1], parts[2].Length > 0, parts[5], parts[6]);
        Result = ways[int.Parse(parts[3], CultureInfo.InvariantCulture)];
        Parameters = [.. parts[4].Split(',').Where(p => p.Length > 0).Select(p => ways[int.Parse(p, CultureInfo.InvariantCulture)])];
    }

    public string Name { get; }

    public string Symbol { get; }

    public bool IsStatic { get; }

    public GameWay Result { get; }

    public GameWay[] Parameters { get; }

    /// <summary>The functions the linker gave the same code.</summary>
    public string Shared { get; }

    /// <summary>How many functions have a copy of it, and the first of them.</summary>
    public string Copies { get; }

    public static List<GameFunction> ReadAll(string list, List<GameWay> ways) => [.. list.Split('\n').Select(l => new GameFunction(l, ways))];
}
