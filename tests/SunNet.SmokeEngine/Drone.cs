using System.Numerics;
using SunNet.Engine;
using SunNet.Engine.JDrama;

namespace SunNet.SmokeEngine;

/// <summary>An actor the game never had: a FLUDD that flies by Mario, touches him and can be hit.</summary>
internal sealed class Drone : TLiveActor
{
    private int _ticks;

    public Drone(Vector3 position)
        : base("drone")
    {
        mPosition = position;
        mScaling = new Vector3(3);
        mMActor = Functions.SMS_MakeMActor("/mario/watergun2/body", "/mario/watergun2/body/wg_mdl1.bmd", 3, 0x10210000);

        // An enemy, that may touch 5 things at once, of the kind of Mario. Then the radius and height it touches with, and is touched with.
        initHitActor(0x10000099, 5, unchecked((int)0x80000000), 150, 200, 150, 200);
    }

    public int Touched { get; private set; }

    public uint Message { get; private set; }

    public int Shadows { get; private set; }

    public override void perform(uint cue, TGraphics graphics)
    {
        if ((cue & 1) != 0)
        {
            _ticks++;
            mPosition += new Vector3(0, MathF.Sin(_ticks * 0.1f) * 4, 0);
            mRotation = new Vector3(0, _ticks * 3 % 360, 0);
            for (int i = 0; i < mColCount; i++)
            {
                Touched += mCollisions[i] == Scene.Mario ? 1 : 0;
            }
        }

        base.perform(cue, graphics);
    }

    public override int receiveMessage(THitActor sender, uint message)
    {
        Message = message;
        return 1;
    }

    public override void requestShadow()
    {
        Shadows++;
        base.requestShadow();
    }
}
