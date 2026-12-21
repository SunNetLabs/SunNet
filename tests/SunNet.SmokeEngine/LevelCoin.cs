using SunNet.Engine;
using SunNet.Engine.JDrama;

namespace SunNet.SmokeEngine;

/// <summary>What the levels of the game get for each of their coins, once it is registered.</summary>
internal sealed class LevelCoin() : TCoin("level coin")
{
    public static int Loaded { get; private set; }

    public static int LoadedAfter { get; private set; }

    public static int Performed { get; private set; }

    public override void load(JSUMemoryInputStream stream)
    {
        base.load(stream);
        Loaded++;
    }

    public override void loadAfter()
    {
        base.loadAfter();
        LoadedAfter++;
    }

    public override void perform(uint cue, TGraphics graphics)
    {
        base.perform(cue, graphics);
        Performed++;
    }
}
