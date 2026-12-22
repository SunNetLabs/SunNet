using SunNet.Native;

namespace SunNet.SmokeMod;

/// <summary>Checks the tables of functions, the events, exceptions, the way back to the game's thread, and the easy side of the library.</summary>
public sealed class SmokeMod : Mod
{
    private readonly StageChecks _stage = new();
    private readonly NewerChecks _newer = new();
    private int _frames;
    private int _ticks;
    private int _playing;
    private IDisposable? _nozzle;

    protected override unsafe void OnLoad()
    {
        Checks.Expect("tables", "awaits", "nozzle", "outside a stage", "in a stage", "drawing", "later");
        SmsApi* api = NativeApi.Table;
        Log.Info($"SMOKE api {api->Major}.{api->Minor}, id {Id}, folder {Folder}, version {Info("version")}, missing {Info("nothing") ?? "null"}, 100% of the text");
        Checks.True(api->Size == (uint)sizeof(SmsApi) || (!NewerChecks.IsNewer && api->Size < (uint)sizeof(SmsApi)));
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
        if (NewerChecks.IsNewer)
        {
            CheckTable("parts", api->Parts, api->Parts->Size, sizeof(SmsPartsApi));
            CheckTable("levels", api->Levels, api->Levels->Size, sizeof(SmsLevelsApi));
            CheckTable("bodies", api->Bodies, api->Bodies->Size, sizeof(SmsBodiesApi));
        }

        Checks.Done("tables");

        EveryEvent.Subscribe();
        Events.Frame += _ => OnFrame();
        Events.Tick += _ => OnTick();
        Events.Frame += _ => throw new InvalidOperationException("thrown on purpose");
        Events.PadRead += OnPadRead;
        Events.PlayerSpawn += _ => _playing = Math.Max(_playing, 1);
        _ = ComeBack();
        LoadChecks.Run();
        _stage.Start();
        _newer.Start();
    }

    private static unsafe void CheckTable(string name, void* table, uint size, int expected, int unused = 0)
    {
        // The tables of an older game end sooner.
        Checks.Equal(name, NewerChecks.IsNewer ? size : Math.Max(size, (uint)expected), (uint)expected);
        int missing = 0;
        for (int i = 1; i < size / sizeof(nint); i++)
        {
            missing += ((nint*)table)[i] == 0 ? 1 : 0;
        }

        Checks.Equal(name + " functions missing", missing, unused);
    }

    private static async Task ComeBack()
    {
        await Task.Delay(100);
        Checks.True(GameThread.IsCurrent);
        Checks.True(!await Task.Run(() => GameThread.IsCurrent));
        Checks.True(GameThread.IsCurrent);
        Checks.Done("awaits");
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
    private void CheckNozzle(int step)
    {
        switch (step)
        {
            case 0:
                Player.HasFludd = true;
                _nozzle = Events.Subscribe((PlayerNozzleEvent e) => e.Cancel(), EventPriority.Early);
                break;
            case 1:
                Checks.Equal("cancelled nozzle change", Player.SetNozzle(Nozzle.Hover, animate: false), false);
                _nozzle?.Dispose();
                Checks.Equal("nozzle change", Player.SetNozzle(Nozzle.Hover, animate: false), true);
                _nozzle = Events.Subscribe((PlayerNozzleEvent e) => e.To = Nozzle.Turbo);
                break;
            case 2:
                _ = Player.SetNozzle(Nozzle.Rocket, animate: false);
                _nozzle?.Dispose();
                Checks.Equal("nozzle a handler chose", Player.Nozzle, Nozzle.Turbo);
                _ = Player.SetNozzle(Nozzle.Spray, animate: false);
                Checks.Done("nozzle");
                break;
        }
    }

    private void OnFrame()
    {
        if (++_frames % 300 == 0)
        {
            Log.Info($"SMOKE {Checks.Verdict}, frame {_frames}, {Seen.Count} kinds of events, {_ticks} ticks");
        }
    }

    private void OnTick()
    {
        // Mario comes into the stage for a while first: what he is told then is forgotten.
        _ticks++;
        _playing += _playing > 0 ? 1 : 0;
        CheckNozzle(_playing - 400);
        _stage.Tick(_playing);
        _newer.Tick(_playing);
    }
}
