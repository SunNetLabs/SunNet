namespace SunNet.SmokeMod;

/// <summary>The events that came, each logged the first time with all it told.</summary>
internal static class Seen
{
    private static readonly HashSet<EventId> Ids = [];

    public static int Count => Ids.Count;

    public static void Add(EventId id, string told)
    {
        if (Ids.Add(id))
        {
            Log.Info($"SMOKE event {id}: {told}");
        }
    }
}
