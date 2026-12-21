using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Two players on one screen, each with their own Mario.</summary>
public static unsafe class SplitScreen
{
    /// <summary>How many players there are: 1 or 2.</summary>
    public static int PlayerCount => Table->HeldFludd->Players();

    /// <summary>The player the game runs as now: 0 or 1.</summary>
    public static int CurrentPlayer => Table->HeldFludd->Player();

    /// <summary>Has <see cref="Player"/> and <see cref="HeldFludd"/> act on a player, until the handler returns.</summary>
    /// <param name="player">0 or 1, or -1 for the current one again.</param>
    public static void Select(int player) => Table->HeldFludd->SelectPlayer(player);

    /// <summary>The part of the screen a player has, 0 to 1 across the whole of it.</summary>
    /// <param name="player">0 or 1.</param>
    /// <returns>Null while the screen is not split.</returns>
    public static Rect? ViewOf(int player)
    {
        float x, y, width, height;
        return Table->HeldFludd->PlayerView(player, &x, &y, &width, &height) != 0 ? new Rect(x, y, width, height) : null;
    }
}
