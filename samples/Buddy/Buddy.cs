using System.Numerics;
using SunNet.Engine;
using SunNet.Engine.JDrama;

/// <summary>An actor the game never had. It derives from the game's own class for actors, and the game treats it as one of its own.</summary>
public sealed class Buddy : TLiveActor
{
    // Change these and save while you play.
    private const float Reach = 1500;
    private const float Size = 1.4f;
    private const float ShotsPerSecond = 10;

    private float _time;
    private float _nextShot;
    private float _yaw;

    public Buddy()
        : base("buddy")
    {
        mPosition = PlaceByMario();
        mScaling = new Vector3(Size);

        // FLUDD's tank, that is in memory as long as Mario is.
        mMActor = Functions.SMS_MakeMActor("/mario/watergun2/body", "/mario/watergun2/body/wg_mdl1.bmd", 3, 0x10210000);

        // It touches nothing, and nothing touches it.
        initHitActor(0x10000099, 0, 0, 0, 0, 0, 0);
    }

    /// <summary>The game calls it several times a tick, each time for something else: 1 is to move.</summary>
    public override void perform(uint cue, TGraphics graphics)
    {
        if ((cue & 1) != 0)
        {
            Move();
        }

        base.perform(cue, graphics);
    }

    /// <summary>The game asks where to draw the model. This one is made lying down: it is stood up first.</summary>
    public override void calcRootMatrix()
    {
        base.calcRootMatrix();
        mMActor.mModel.unk20 = Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateRotationY(_yaw) * Matrix4x4.CreateTranslation(mPosition);
    }

    private static Vector3 PlaceByMario()
    {
        Vector3 forward = Player.Forward;
        return Player.Position + new Vector3(-forward.Z * 120, 170, forward.X * 120) - (forward * 40);
    }

    private void Move()
    {
        float seconds = 1f / Game.TicksPerSecond;
        _time += seconds;

        // The same at 30 ticks a second and at 120.
        mPosition = Vector3.Lerp(mPosition, PlaceByMario() + new Vector3(0, MathF.Sin(_time * 3) * 12, 0), 1 - MathF.Exp(-5 * seconds));

        GameObject enemy = Stage.ActorsNear(Player.Position, Reach, ActorStates.SmallEnemy).FirstOrDefault();
        Vector3 toward = enemy.IsNone ? Player.Forward : Vector3.Normalize(enemy.Position + new Vector3(0, 40, 0) - mPosition);
        _yaw = MathF.Atan2(toward.X, toward.Z);
        if (!enemy.IsNone && _time >= _nextShot && Water.NozzleDrop() is { } drop)
        {
            _nextShot = _time + (1 / ShotsPerSecond);
            drop.Position = mPosition + (toward * 60);
            drop.Velocity = toward * MathF.Max(drop.Velocity.Length(), 20);
            _ = Water.Emit(drop);
        }
    }
}
