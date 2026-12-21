using System.Numerics;

/// <summary>The first version: fails in every way a script may, and counts how long it lives after an edit that does not compile.</summary>
public sealed class SmokeScript : Mod
{
    private readonly Setting<int> _speed = Settings.Number("speed", "Speed", 3, min: 1, max: 9);
    private readonly DateTime _saved = File.GetLastWriteTimeUtc(Path.Combine(Mod.Folder, "main.cs"));
    private int _ticks;
    private int _after;

    protected override void OnLoad()
    {
        ModFiles.Own.WriteText("caught.txt", Caught() ? "yes" : "no");
        Game.HideHud(HudParts.All);
        _ = Wait();
        new Thread(() => Pit.Fall()).Start();
        Events.Tick += _ => OnTick();
        Events.Draw += _ => Draw.Text($"First version, speed {_speed}", new Vector2(20, 200), 20, Color.Red);
        Log.Info("First version loaded");
    }

    protected override void OnUnload() => Log.Info($"First version gone after {_ticks} ticks");

    private static bool Caught()
    {
        try
        {
            return Pit.Fall() < 0;
        }
        catch (NullReferenceException)
        {
            return true;
        }
    }

    private static async Task Wait()
    {
        await Task.Delay(500);
        ModFiles.Own.WriteText("awaited.txt", GameThread.IsCurrent ? "yes" : "no");
    }

    private void OnTick()
    {
        _ticks++;
        if (_ticks == 30)
        {
            GC.Collect();
            _ = Pit.Fall();
        }

        if (_ticks % 30 == 0 && File.GetLastWriteTimeUtc(Path.Combine(Mod.Folder, "main.cs")) != _saved)
        {
            ModFiles.Own.WriteText("after-error.txt", $"{++_after}");
        }
    }
}
