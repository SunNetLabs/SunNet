using System.Numerics;

/// <summary>The mod. Save this file while the game runs: it is loaded again.</summary>
public sealed class MyScript : Mod
{
    // Shown in the game's Mods menu (F1), and remembered.
    private readonly Setting<bool> _show = Settings.Toggle("show", "Show Mario's speed", true);

    protected override void OnLoad()
    {
        Log.Info("Hello, Isle Delfino!");
        Events.Draw += _ => OnDraw();
    }

    private void OnDraw()
    {
        if (_show && Player.Exists && Draw.Panel(Anchor.Left, 110, 28) is { } panel)
        {
            Draw.Rect(panel, Color.Black.WithAlpha(120));
            Draw.Text($"Speed: {Player.ForwardSpeed:0}", new Vector2(panel.X + 8, panel.Y + 6), 16, Color.Yellow);
        }
    }
}
