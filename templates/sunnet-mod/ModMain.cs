using System.Numerics;

namespace MyMod;

/// <summary>The mod: the game makes one as it loads it.</summary>
public sealed class ModMain : Mod
{
    // Shown in the game's Mods menu (F1), and remembered.
    private readonly Setting<bool> _show = Settings.Toggle("show", "Count the jumps on the screen", true);

    private int _jumps;

    protected override void OnLoad()
    {
        Log.Info("Hello, Isle Delfino!");
        Events.PlayerJump += e => _jumps++;
        Events.Draw += e => OnDraw();
    }

    private void OnDraw()
    {
        if (_show && Player.Exists && Draw.Panel(Anchor.Left, 110, 28) is { } panel)
        {
            Draw.Rect(panel, Color.Black.WithAlpha(120));
            Draw.Text($"Jumps: {_jumps}", new Vector2(panel.X + 8, panel.Y + 6), 16, Color.Yellow);
        }
    }
}
