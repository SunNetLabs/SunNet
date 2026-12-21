namespace HelloSunshine;

/// <summary>Tells the log of Mario's jumps, and halves the damage he takes.</summary>
public sealed class HelloSunshineMod : Mod
{
    private int _jumps;

    protected override void OnLoad()
    {
        Log.Info("Hello, Isle Delfino!");
        Events.StageStart += e => Log.Info($"Stage {e.Area}, episode {e.Episode}");
        Events.PlayerJump += OnJump;
        Events.PlayerDamage += e => e.Amount = (e.Amount + 1) / 2;
    }

    protected override void OnUnload() => Log.Info($"Mario jumped {_jumps} times.");

    private void OnJump(PlayerJumpEvent e)
    {
        _jumps++;
        Log.Info($"{e.Status} from {e.Position}");
    }
}
