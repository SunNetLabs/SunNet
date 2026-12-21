using System.Numerics;
using SunNet.Engine;
using SunNet.Engine.JDrama;

namespace SunNet.SmokeEngine;

/// <summary>A coin of the game that goes round Mario, and that he cannot take.</summary>
internal sealed class CircleCoin(float start) : TCoin("circle coin")
{
    private float _angle = start;

    public static int Turns { get; private set; }

    public static int Touched { get; private set; }

    public static int Taken { get; private set; }

    public static Vector3 PlaceFor(float angle) => Player.Position + new Vector3(MathF.Cos(angle) * 250, 120, MathF.Sin(angle) * 250);

    public override void perform(uint cue, TGraphics graphics)
    {
        if ((cue & 1) != 0)
        {
            Turns++;
            _angle += 0.03f;
            mPosition = PlaceFor(_angle);
        }

        base.perform(cue, graphics);
    }

    public override void touchPlayer(THitActor player) => Touched++;

    public override void taken(THitActor by) => Taken++;
}
