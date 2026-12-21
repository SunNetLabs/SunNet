namespace SunNet.Hosting;

/// <summary>What is done as the mod is loaded, before its own <see cref="Mod.OnLoad"/>.</summary>
internal static class Startup
{
    private static readonly List<Action<Mod>> Steps = [];

    /// <summary>Notes something to do each time the mod is loaded: the player may switch it off and on again.</summary>
    public static void Note(Action<Mod> step) => Steps.Add(step);

    public static void Run(Mod mod)
    {
        foreach (Action<Mod> step in Steps)
        {
            step(mod);
        }
    }
}
