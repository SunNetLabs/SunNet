using System.Numerics;

/// <summary>The second version: says whether the first went through all it had to.</summary>
public sealed class SmokeScript : Mod
{
    private readonly Setting<int> _speed = Settings.Number("speed", "Speed", 3, min: 1, max: 9);
    private int _ticks;

    protected override void OnLoad()
    {
        Log.Info("Second version loaded");
        Events.Draw += _ => Draw.Text($"Second version, speed {_speed}", new Vector2(20, 230), 20, Color.Green);
        Events.Tick += _ => OnTick();
    }

    private void OnTick()
    {
        if (++_ticks != 60)
        {
            return;
        }

        string? caught = ModFiles.Own.ReadText("caught.txt"), awaited = ModFiles.Own.ReadText("awaited.txt"), after = ModFiles.Own.ReadText("after-error.txt");
        bool passed = caught == "yes" && awaited == "yes" && after is not null;
        Log.Info($"SCRIPT SMOKE {(passed ? "PASSED" : "FAILED")}: caught {caught}, awaited {awaited}, quarter seconds lived after the error {after}");
    }
}
