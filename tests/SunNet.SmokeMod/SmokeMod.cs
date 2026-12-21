using SunNet.Native;

namespace SunNet.SmokeMod;

/// <summary>Checks the tables of functions, the events, exceptions and the way back to the game's thread.</summary>
public sealed class SmokeMod : Mod
{
    // 17 sizes, 16 tables without a missing function, 2 awaits, 3 nozzle changes.
    private const int Checks = 38;

    private static int _passed;
    private static int _failed;

    private int _frames;
    private int _ticks;
    private IDisposable? _nozzle;

    protected override unsafe void OnLoad()
    {
        SmsApi* api = NativeApi.Table;
        Log.Info($"SMOKE api {api->Major}.{api->Minor}, id {Id}, folder {Folder}, version {Info("version")}, missing {Info("nothing") ?? "null"}, 100% of the text");
        Check("api", api->Size, sizeof(SmsApi));
        CheckTable("core", api->Core, api->Core->Size, sizeof(SmsCoreApi));
        CheckTable("game", api->Game, api->Game->Size, sizeof(SmsGameApi));
        CheckTable("player", api->Player, api->Player->Size, sizeof(SmsPlayerApi));
        CheckTable("camera", api->Camera, api->Camera->Size, sizeof(SmsCameraApi));
        CheckTable("draw", api->Draw, api->Draw->Size, sizeof(SmsDrawApi));
        CheckTable("input", api->Input, api->Input->Size, sizeof(SmsInputApi));
        CheckTable("config", api->Config, api->Config->Size, sizeof(SmsConfigApi));
        CheckTable("audio", api->Audio, api->Audio->Size, sizeof(SmsAudioApi));
        CheckTable("native", api->Native, api->Native->Size, sizeof(SmsNativeApi));
        CheckTable("net", api->Net, api->Net->Size, sizeof(SmsNetApi));
        CheckTable("world", api->World, api->World->Size, sizeof(SmsWorldApi));
        CheckTable("files", api->Files, api->Files->Size, sizeof(SmsFilesApi));
        CheckTable("held_fludd", api->HeldFludd, api->HeldFludd->Size, sizeof(SmsHeldFluddApi), 2);
        CheckTable("water", api->Water, api->Water->Size, sizeof(SmsWaterApi));
        CheckTable("actor", api->Actor, api->Actor->Size, sizeof(SmsActorApi));
        CheckTable("models", api->Models, api->Models->Size, sizeof(SmsModelApi));

        EveryEvent.Subscribe();
        Events.Frame += _ => OnFrame();
        Events.Tick += _ => OnTick();
        Events.Frame += _ => throw new InvalidOperationException("thrown on purpose");
        Events.PadRead += OnPadRead;
        _ = ComeBack();
    }

    private static unsafe void CheckTable(string name, void* table, uint size, int expected, int unused = 0)
    {
        Check(name, size, expected);
        int missing = 0;
        for (int i = 1; i < size / sizeof(nint); i++)
        {
            missing += ((nint*)table)[i] == 0 ? 1 : 0;
        }

        Check(name + " functions missing", (uint)missing, unused);
    }

    private static void Check(string what, uint actual, int expected)
    {
        if (actual == expected)
        {
            _passed++;
            Log.Info($"SMOKE ok {what}: {actual}");
        }
        else
        {
            _failed++;
            Log.Error($"SMOKE FAILED {what}: {actual}, expected {expected}");
        }
    }

    private static async Task ComeBack()
    {
        await Task.Delay(100);
        Check("await comes back to the game's thread", GameThread.IsCurrent ? 1u : 0, 1);
        _ = await Task.Run(() => GameThread.IsCurrent) ? throw new InvalidOperationException() : 0;
        Check("and again", GameThread.IsCurrent ? 1u : 0, 1);
    }

    /// <summary>Plays for Mario: he jumps, then sprays as he runs.</summary>
    private void OnPadRead(PadReadEvent e)
    {
        int step = _frames % 240;
        ref PadStatus pad = ref e.Pads[0];
        if (step is >= 60 and < 70)
        {
            pad.Buttons |= PadButtons.A;
        }
        else if (step >= 120)
        {
            pad.StickY = 80;
            pad.Buttons |= PadButtons.R;
            pad.TriggerR = 255;
        }
    }

    /// <summary>Refuses, lets through, then changes FLUDD's nozzle, over three ticks: a handler added in another counts from the next event on.</summary>
    private unsafe void CheckNozzle(int step)
    {
        SmsPlayerApi* player = NativeApi.Table->Player;
        switch (step)
        {
            case 0:
                _ = player->SetFludd(1);
                _nozzle = Events.Subscribe((PlayerNozzleEvent e) => e.Cancel(), EventPriority.Early);
                break;
            case 1:
                Check("cancelled nozzle change", (uint)player->SetNozzle((int)Nozzle.Hover, 0), 0);
                _nozzle?.Dispose();
                Check("nozzle change", (uint)player->SetNozzle((int)Nozzle.Hover, 0), 1);
                _nozzle = Events.Subscribe((PlayerNozzleEvent e) => e.To = Nozzle.Turbo);
                break;
            case 2:
                _ = player->SetNozzle((int)Nozzle.Rocket, 0);
                _nozzle?.Dispose();
                SmsPlayer now = default;
                now.Size = (uint)sizeof(SmsPlayer);
                _ = player->Get(&now);
                Check("nozzle a handler chose", (uint)now.CurrentNozzle, (int)Nozzle.Turbo);
                _ = player->SetNozzle((int)Nozzle.Spray, 0);
                break;
        }
    }

    private void OnFrame()
    {
        if (++_frames % 300 == 0)
        {
            // Said again and again: the game's log may lose a line when two of its threads write at once.
            Log.Info($"SMOKE {(_failed == 0 && _passed == Checks ? "PASSED" : "so far")}: {_passed} of {Checks} checks, {_failed} failed, frame {_frames}, {Seen.Count} kinds of events, {_ticks} ticks");
        }
    }

    private unsafe void OnTick()
    {
        CheckNozzle(_ticks - 2000);
        if (++_ticks != 60)
        {
            return;
        }

        // Values only the game knows: they come right when the structs are laid out as its own.
        SmsPlayer player = default;
        player.Size = (uint)sizeof(SmsPlayer);
        NativeApi.Table->Player->Get(&player);
        SmsGameState state = default;
        state.Size = (uint)sizeof(SmsGameState);
        NativeApi.Table->Game->State(&state);
        Log.Info($"SMOKE player {player.Position}, health {player.Health}/{player.MaxHealth}, water {player.Water}/{player.MaxWater}, status {(MarioStatus)player.Status}, gravity {player.Gravity}");
        Log.Info($"SMOKE stage {state.Area}/{state.Episode}, {(GameMode)state.Mode}, file {state.SaveFile}, {state.TicksPerSecond} ticks a second");
    }
}
