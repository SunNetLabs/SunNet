using SunNet.Engine;
using SunNet.Engine.JDrama;

namespace SunNet.SmokeEngine;

/// <summary>An actor whose functions throw: the game must not notice.</summary>
internal class Broken() : TLiveActor("broken")
{
    public int Calls { get; private set; }

    public override void perform(uint cue, TGraphics graphics)
    {
        Calls++;
        throw new InvalidOperationException("thrown on purpose in perform");
    }
}
