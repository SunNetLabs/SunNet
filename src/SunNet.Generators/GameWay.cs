using System.Collections.Generic;

namespace SunNet.Generators;

/// <summary>How a type goes between C# and the game's functions: a line of SunNet.Engine's GameTypes.</summary>
internal sealed class GameWay
{
    private readonly string _toNative;
    private readonly string _toManaged;
    private readonly string _before;

    private GameWay(string line)
    {
        string[] parts = line.Split('\t');
        (Type, Native, _toNative, _toManaged, _before) = (parts[0], parts[1], parts[2], parts[3], parts[4]);
        IsReference = parts[5].Length > 0;
        IsHidden = parts[6].Length > 0;
    }

    /// <summary>What a mod sees.</summary>
    public string Type { get; }

    /// <summary>What the game's function takes.</summary>
    public string Native { get; }

    /// <summary>The mod may change it for the one that calls.</summary>
    public bool IsReference { get; }

    /// <summary>Returned in a place that the caller gives.</summary>
    public bool IsHidden { get; }

    public bool IsVoid => Type == "void";

    /// <summary>An object of the game, and not a value.</summary>
    public bool IsClass => _toManaged.Contains("HookValues.At<") || _toManaged.Contains("HookValues.Copy<");

    /// <summary>What it is made of has to be a variable.</summary>
    public bool NeedsPlace => _toManaged.Contains("&$");

    public bool GivesPlace => _toNative.Contains("&$");

    public static List<GameWay> ReadAll(string list)
    {
        var all = new List<GameWay>();
        foreach (string line in list.Split('\n'))
        {
            all.Add(new GameWay(line));
        }

        return all;
    }

    /// <summary>An object of the game.</summary>
    /// <param name="type">Its full name.</param>
    public static GameWay ForClass(string type) => new($"{type}\tnint\tglobal::SunNet.Engine.HookValues.To($)\tglobal::SunNet.Engine.HookValues.At<{type}>($)\t\t\t");

    /// <summary>A number or an address, that is the same on both sides.</summary>
    /// <param name="type">Its name.</param>
    public static GameWay ForValue(string type) => new($"{type}\t{type}\t$\t$\t\t\t");

    public string ToNative(string name) => _toNative.Replace("$", name);

    public string ToManaged(string name) => _toManaged.Replace("$", name);

    public string Before(string name) => _before.Replace("$", name);
}
