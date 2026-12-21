using SunNet.Engine;
using SunNet.Engine.JDrama;

namespace SunNet.SmokeEngine;

/// <summary>A coin the game made itself, that does something else from then on.</summary>
internal sealed class TakenOver(TCoin coin) : TCoin(coin)
{
    public int Performed { get; private set; }

    public override void perform(uint cue, TGraphics graphics)
    {
        Performed++;
        base.perform(cue, graphics);
    }
}
