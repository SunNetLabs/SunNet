using System.Numerics;

namespace AirJump;

/// <summary>Press A in the air: FLUDD's water throws Mario up again.</summary>
public sealed class AirJumpMod : Mod
{
    private static readonly Color Ready = new(0x40D8FFFF);
    private static readonly Color Spent = new(0x40506080);

    // These lines show in the game's Mods menu (F1), and the game remembers what the player chose.
    private readonly Setting<int> _jumps = Settings.Number("jumps", "Jumps in the air", 1, min: 1, max: 5);
    private readonly Setting<int> _water = Settings.Number("water", "Water a jump uses (%)", 5, min: 0, max: 50, step: 5);
    private readonly Setting<float> _strength = Settings.Number("strength", "Strength", 48f, min: 20, max: 80, step: 2);
    private readonly Setting<bool> _panel = Settings.Toggle("panel", "Show the jumps left", true);
    private readonly KeyBinding _refill = Input.Bind("refill", Key.R);

    private int _used;

    /// <summary>What a jump takes from the tank.</summary>
    private int Cost => Player.MaxWater * _water / 100;

    private bool CanJump => _used < _jumps && Player.HasFludd && Player.Water >= Cost
        && Player.Status is MarioStatus.Jump or MarioStatus.SecondJump or MarioStatus.TripleJump or MarioStatus.BackFlip or MarioStatus.Landing;

    protected override void OnLoad()
    {
        Events.StageStart += _ => _used = 0;
        Events.Tick += _ => OnTick();
        Events.Draw += _ => OnDraw();
    }

    private void OnTick()
    {
        if (_refill.WasPressed)
        {
            Player.Water = Player.MaxWater;
            Sound.Play(SystemSound.Heal);
        }

        if (Player.IsOnGround || Player.IsInWater)
        {
            _used = 0;
        }
        else if (Input.Pad().WasPressed(PadButtons.A) && CanJump)
        {
            Jump();
        }
    }

    private void Jump()
    {
        Vector3 speed = Player.Velocity;
        if (!Player.SetStatus(MarioStatus.TripleJump))
        {
            return;
        }

        _used++;
        Player.Velocity = speed with { Y = _strength };
        Player.Water -= Cost;

        // A fall is counted from here: a jump just above the ground saves Mario.
        Player.SetFallStart(Player.Position.Y);
        Stage.Splash(Player.Position, 30);
        Sound.Play(SystemSound.Appear);
        Log.Info($"Air jump {_used} of {_jumps.Value}");
    }

    private void OnDraw()
    {
        // Asked each frame: the place moves when another mod has a panel on the same side.
        float width = 20 + (_jumps * 20);
        if (!_panel || !Player.Exists || Game.IsPaused || Draw.Panel(Anchor.Left, width, 44) is not { } panel)
        {
            return;
        }

        Draw.Rect(panel, Color.Black.WithAlpha(120));
        Draw.Text("AIR", new Vector2(panel.X + 10, panel.Y + 4), 14, Color.White);
        for (int i = 0; i < _jumps; i++)
        {
            Draw.Circle(new Vector2(panel.X + 20 + (i * 20), panel.Y + 30), 7, i < _jumps - _used ? Ready : Spent);
        }
    }
}
