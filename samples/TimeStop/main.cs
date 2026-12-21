using SunNet.Engine;
using SunNet.Engine.JDrama;

/// <summary>Press T, or down on the D-pad: time stops for all but Mario. The game has nothing for that, so the mod hooks what moves its actors.</summary>
public sealed class TimeStop : Mod
{
    // What the game calls perform for: 1 moves an actor, 2 moves its model.
    private const uint Moves = 1 | 2;

    private readonly Setting<float> _seconds = Settings.Number("seconds", "Seconds without time", 5f, min: 1, max: 30);
    private readonly KeyBinding _stop = Input.Bind("stop", Key.T);

    private float _left;

    protected override void OnLoad()
    {
        Events.Tick += e => _left = _stop.WasPressed || Input.Pad().WasPressed(PadButtons.Down) ? _seconds : _left - e.DeltaTime;
        Events.Draw += _ => OnDraw();
    }

    /// <summary>In place of the function of the enemies, the objects and all that moves: the game's own runs, and is not asked to move.</summary>
    [Hook(typeof(TLiveActor), nameof(TLiveActor.perform))]
    private void OnActor(Action<TLiveActor, uint, TGraphics> original, TLiveActor actor, uint cue, TGraphics graphics) =>
        original(actor, _left > 0 ? cue & ~Moves : cue, graphics);

    /// <summary>Those who live there have a function of their own.</summary>
    [Hook(typeof(TBaseNPC), nameof(TBaseNPC.perform))]
    private void OnNpc(Action<TBaseNPC, uint, TGraphics> original, TBaseNPC npc, uint cue, TGraphics graphics) =>
        original(npc, _left > 0 ? cue & ~Moves : cue, graphics);

    private void OnDraw()
    {
        if (_left > 0 && Draw.Panel(Anchor.Top, 120, 34) is { } panel)
        {
            Draw.Rect(panel, Color.Black.WithAlpha(150));
            Draw.Text($"{_left:0.0} s", new System.Numerics.Vector2(panel.X + 34, panel.Y + 8), 18, Color.Cyan);
        }
    }
}
