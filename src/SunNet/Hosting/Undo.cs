namespace SunNet.Hosting;

/// <summary>What to put back in the game when the mod goes: a script loaded again starts from the game as it was.</summary>
internal static class Undo
{
    private static readonly Dictionary<object, Action> Steps = [];

    /// <summary>Notes how to put something back. The last note under a key counts.</summary>
    public static void Note(object key, Action step) => Steps[key] = step;

    /// <summary>There is nothing to put back any more.</summary>
    public static void Forget(object key) => Steps.Remove(key);

    public static void Run()
    {
        Action[] steps = [.. Steps.Values];
        Steps.Clear();
        foreach (Action step in steps)
        {
            try
            {
                step();
            }
            catch (Exception e)
            {
                Log.Error("Something the mod changed could not be put back", e);
            }
        }

        // The steps go through the functions that note them.
        Steps.Clear();
    }
}
