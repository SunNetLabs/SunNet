using System.Diagnostics;
using System.Numerics;
using SunNet.Engine;
using SunNet.Engine.JDrama;

/// <summary>A coin of the game that goes round Mario.</summary>
public sealed class RoundCoin(float start) : TCoin("round coin")
{
    // The edit of the runner makes it another: the coins turn the other way, and are fewer.
    private const float Speed = -0.03f;

    private float _angle = start;

    public static int Turns { get; private set; }

    public override void perform(uint cue, TGraphics graphics)
    {
        if ((cue & 1) != 0)
        {
            Turns++;
            _angle += Speed;
            mPosition = Player.Position + new Vector3(MathF.Cos(_angle) * 250, 120, MathF.Sin(_angle) * 250);
        }

        base.perform(cue, graphics);
    }
}

public sealed class EngineScript : Mod
{
    private const int Coins = 5;

    // The version before this one has its hook taken away, or this would add to it.
    private const float Bonus = 20;

    private int _ticks;
    private int _performs;

    protected override void OnLoad()
    {
        var watch = Stopwatch.StartNew();
        nint perform = GameProgram.Current.FindSymbol("_ZN5TCoin7performEjPN6JDrama9TGraphicsE");
        Log.Info($"ENGINE SCRIPT with {Coins} coins: the game was read in {watch.ElapsedMilliseconds} ms, {(perform != 0 ? "found" : "NOT FOUND")}");
        Events.PadRead += e => e.Pads[0].Buttons |= _ticks % 40 < 5 ? PadButtons.A : 0;
        Events.Tick += _ => OnTick();
    }

    [Hook(typeof(TMario), nameof(TMario.perform))]
    private void OnPerform(Action<TMario, uint, TGraphics> original, TMario mario, uint cue, TGraphics graphics)
    {
        _performs++;
        original(mario, cue, graphics);
    }

    // The smoke test of the engine hooks it as well, and throws there: this gets the game's own then.
    [Hook(typeof(TMario), nameof(TMario.getPumpFrame))]
    private static float OnPump(Func<TMario, float> original, TMario mario) => original(mario) + Bonus;

    private void OnTick()
    {
        if (!Player.Exists)
        {
            return;
        }

        _ticks++;
        if (_ticks == 100)
        {
            int before = Scene.Actors(SceneGroup.Items).Count();
            for (int i = 0; i < Coins; i++)
            {
                var coin = new RoundCoin(i * MathF.Tau / Coins) { mScaling = Vector3.One };
                coin.initAndRegister("coin");
                coin.appear();
            }

            Log.Info($"ENGINE SCRIPT items before {before}, after {Scene.Actors(SceneGroup.Items).Count()}, named {Scene.Actors(SceneGroup.Items).Count(a => a.mName == "round coin")}");
        }

        if (_ticks == 400)
        {
            float pump = Scene.Mario!.getPumpFrame();
            bool isGood = RoundCoin.Turns > 0 && _performs > 400 && pump == Bonus;
            Log.Info($"ENGINE SCRIPT {(isGood ? "good" : "BAD")} with {Coins}: {RoundCoin.Turns} turns, {_performs} hooked performs, a pump of {pump}");
        }
    }
}
