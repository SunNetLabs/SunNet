using System.Runtime.CompilerServices;

namespace SunNet.SmokeMod;

/// <summary>What was checked in the game, and what is still to be.</summary>
internal static class Checks
{
    private static readonly HashSet<string> Groups = ["tables", "awaits", "nozzle", "outside a stage", "in a stage", "drawing", "later"];

    private static int _passed;
    private static int _failed;

    /// <summary>What the log says again and again: the game's log may lose a line when two of its threads write at once.</summary>
    public static string Verdict => _failed > 0 ? $"FAILED: {_failed} checks, {_passed} good" : Groups.Count > 0 ? $"so far: {_passed} checks good, still to come: {string.Join(", ", Groups)}" : $"PASSED: {_passed} checks";

    public static void Equal<T>(string what, T actual, T expected)
    {
        if (EqualityComparer<T>.Default.Equals(actual, expected))
        {
            _passed++;
            Log.Info($"SMOKE ok {what}: {actual}");
        }
        else
        {
            _failed++;
            Log.Error($"SMOKE FAILED {what}: {actual}, expected {expected}");
        }
    }

    public static void True(bool actual, [CallerArgumentExpression(nameof(actual))] string what = "") => Equal(what, actual, true);

    public static void Near(string what, float actual, float expected, float room = 0.01f)
    {
        if (MathF.Abs(actual - expected) <= room)
        {
            _passed++;
            Log.Info($"SMOKE ok {what}: {actual}");
        }
        else
        {
            _failed++;
            Log.Error($"SMOKE FAILED {what}: {actual}, expected about {expected}");
        }
    }

    /// <summary>A group of checks is over. An exception in the middle of one leaves it to come for ever.</summary>
    public static void Done(string group) => Groups.Remove(group);
}
