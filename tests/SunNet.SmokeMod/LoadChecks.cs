using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SunNet.SmokeMod;

/// <summary>What a mod may do as it loads: settings, files, keys, worlds, messages to other mods.</summary>
internal static unsafe class LoadChecks
{
    private static readonly CustomEvent<long> Asked = new("sunnet.smoke.asked");

    public static void Run()
    {
        Checks.True(Mod.IsLoaded(Mod.Id) || !Mod.IsLoaded("nobody"));
        Checks.True(Game.Build.Length > 0 && Game.NativeBuild.Length > 0);
        Checks.Equal("size of a pointer", Game.PointerSize, sizeof(nint));
        Checks.True(Game.Time > 0);
        Checks.True(!Game.IsEclipse);
        CheckSettings();
        CheckFiles();
        CheckKeys();
        CheckWorlds();

        _ = Asked.Subscribe(e => e.Data++);
        long value = 41;
        Checks.Equal("custom event cancelled", Asked.Raise(ref value), false);
        Checks.Equal("custom event", value, 42);
        Checks.True(Services.Provide("sunnet.smoke.twice", 3, new Doubler { Twice = &Twice }));
        Checks.Equal("service", Services.Require<Doubler>("sunnet.smoke.twice", 2) is { } service ? service.Twice(21) : 0, 42);
        Checks.True(Services.Require<Doubler>("sunnet.smoke.twice", 4) is null);

        Checks.Equal("role", Net.Role, NetRole.Off);
        Checks.True(Net.LocalSlot is null && Net.Players.Length == 0 && Net.Session == 0 && !Net.IsDedicated);
        Checks.True(!Net.Everyone.Notice("nobody hears"));
        Checks.Done("outside a stage");
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Twice(int value) => value * 2;

    private static void CheckSettings()
    {
        Setting<bool> toggle = Settings.Toggle("toggle", "A toggle");
        toggle.Value = true;
        Checks.True(toggle);
        toggle.Value = false;
        Checks.True(!toggle);
        Setting<float> slider = Settings.Number("slider", "A number", 0.5f, 0, 1);
        slider.Value = 0.25f;
        Checks.Near("slider", slider, 0.25f);
        Setting<int> number = Settings.Number("number", "A whole number", 3, 0, 10);
        number.Value = 7;
        Checks.Equal("number", number.Value, 7);
        Setting<Nozzle> nozzle = Settings.Choice("nozzle", "A choice", Nozzle.Hover);
        nozzle.Value = Nozzle.Turbo;
        Checks.Equal("choice", nozzle.Value, Nozzle.Turbo);
        Settings.Button("button", "A button", () => Log.Info("SMOKE button"));
        Settings.Set("name", "Peach à la plage");
        Checks.Equal("text setting", Settings.Get("name", ""), "Peach à la plage");
        Checks.Equal("setting not there", Settings.Get("nothing", "default"), "default");
        Settings.Save();
    }

    private static void CheckFiles()
    {
        Checks.True(ModFiles.Own.WriteText("smoke.txt", "kept"));
        Checks.Equal("file", ModFiles.Own.ReadText("smoke.txt"), "kept");
        Checks.True(ModFiles.Own.Write("empty", []));
        Checks.Equal("empty file", ModFiles.Own.Read("empty")?.Length, 0);
        Checks.True(!ModFiles.Own.WriteText("../out", "no"));
        Checks.True(ModFiles.Own.Delete("smoke.txt") && ModFiles.Own.Delete("empty"));
        Checks.True(ModFiles.Own.Read("smoke.txt") is null);
        Checks.True(Directory.Exists(ModFiles.Folder) && Directory.Exists(Mod.DataFolder));
    }

    private static void CheckKeys()
    {
        Checks.Equal("F3", Input.FindKey("F3"), Key.F3);
        Checks.Equal("key of no name", Input.FindKey("no such key"), Key.None);
        Checks.Equal("bound key", Input.Bind("smoke", Key.Keypad7).Key, Key.Keypad7);
        foreach (Key key in Enum.GetValues<Key>())
        {
            // The game names keys as SDL does: the name of each number must be the one the enum gives it.
            if (key != Key.None && Input.FindKey(Input.NameOf(key)) != key)
            {
                Checks.Equal($"key {key} named {Input.NameOf(key)}", Input.FindKey(Input.NameOf(key)), key);
            }
        }

        Checks.Equal("letter", Input.NameOf(Key.Q), "Q");
        Checks.Equal("keypad", Input.NameOf(Key.KeypadPlus), "Keypad +");
        Checks.Equal("right side", Input.NameOf(Key.RightShift), "Right Shift");
    }

    private static void CheckWorlds()
    {
        Checks.Equal("plaza", World.KindOf(Area.DelfinoPlaza), AreaKind.Plaza);
        Checks.Equal("world", World.KindOf(Area.BiancoHills), AreaKind.World);
        Checks.Equal("hotel's world", World.WorldOf(Area.HotelDelfino), Area.SirenaBeach);
        Checks.Equal("episodes", World.CountEpisodes(Area.BiancoHills), 8);
        int shine = World.ShineOf(Area.BiancoHills, 2) ?? -1;
        Checks.Equal("episode of a Shine", World.EpisodeOf(shine), (Area.BiancoHills, 2));
        Checks.True(World.SetEpisodeName(Area.BiancoHills, 0, "Road to C#"));
        Checks.Equal("episode renamed", World.EpisodeName(Area.BiancoHills, 0), "Road to C#");
        Checks.True(World.SetEpisodeName(Area.BiancoHills, 0, null));
    }

    /// <summary>The names the game reads from the disc: not there yet as a mod loads.</summary>
    public static void CheckNames()
    {
        Checks.True(World.EpisodeName(Area.BiancoHills, 0).Length > 0);
        foreach (Area area in Enum.GetValues<Area>())
        {
            Log.Info($"SMOKE area {area}: {Stage.NameOf(area)}, {World.KindOf(area)}, {World.EpisodeName(area, 0)}");
            Checks.Equal($"{area} has a name", Stage.NameOf(area).Length > 0, area is not Area.None);
        }
    }

    private struct Doubler
    {
        public delegate* unmanaged[Cdecl]<int, int> Twice;
    }
}
