using System.Numerics;

/// <summary>Hold A as Mario falls: he comes down slowly. Change a number here and save while you play.</summary>
public sealed class Glide : Mod
{
    private readonly Setting<float> _speed = Settings.Number("speed", "Falling speed", 4f, min: 1, max: 20);

    private bool _gliding;

    protected override void OnLoad()
    {
        Events.Tick += _ => OnTick();
        Events.Draw += _ => OnDraw();
    }

    private void OnTick()
    {
        _gliding = !Player.IsOnGround && !Player.IsInWater && Player.Velocity.Y < -_speed && Input.Pad().IsDown(PadButtons.A);
        if (_gliding)
        {
            Player.Velocity = Player.Velocity with { Y = -_speed };

            // He has not fallen from high: he lands on his feet.
            Player.SetFallStart(Player.Position.Y);
        }
    }

    private void OnDraw()
    {
        if (_gliding)
        {
            Draw.WorldRing(Player.Position, 80, 3, Color.Cyan);
        }
    }
}
