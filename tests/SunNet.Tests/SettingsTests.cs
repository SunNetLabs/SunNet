using SunNet.Hosting;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>The mod's lines of the game's Mods menu.</summary>
[Collection("The one game")]
public sealed unsafe class SettingsTests : IDisposable
{
    public void Dispose() => ModRuntime.Unload();

    [Fact]
    public void ASettingHoldsWhatThePlayerChose()
    {
        Setting<bool>? on = null;
        Setting<float>? speed = null;
        Setting<Nozzle>? nozzle = null;
        _ = FakeGame.Load(new TestMod(() =>
        {
            on = Settings.Toggle("on", "Enabled", true);
            speed = Settings.Number("speed", "Speed", 1.5f, 0, 3);
            nozzle = Settings.Choice("nozzle", "Nozzle", Nozzle.Hover);
        }));
        Assert.True(on!);
        Assert.Equal(1.5f, speed!.Value);
        Assert.Equal(Nozzle.Hover, nozzle!.Value);

        (SmsOption option, string key, string label, string[] choices) = FakeGame.Options[2];
        Assert.Equal(("nozzle", "Nozzle", (int)OptionType.Choice), (key, label, option.Type));
        Assert.Equal(Enum.GetNames<Nozzle>(), choices);

        // The menu changes the choice, not the enum's value.
        int rocket = Array.IndexOf(choices, "Rocket");
        FakeGame.Values["nozzle"] = rocket;
        Assert.Equal(Nozzle.Rocket, nozzle.Value);
        nozzle.Value = Nozzle.Spray;
        Assert.Equal(Array.IndexOf(choices, "Spray"), FakeGame.Values["nozzle"]);
        on!.Value = false;
        Assert.False(on);
    }

    [Fact]
    public void TheMenuCallsTheMod()
    {
        int volume = 0, presses = 0;
        _ = FakeGame.Load(new TestMod(() =>
        {
            Settings.Number("volume", "Volume", 5, 0, 10).Changed += v => volume = v;
            Settings.Button("reset", "Reset", () => presses++);
            Settings.Button("broken", "Broken", () => throw new InvalidOperationException("no"));
        }));
        FakeGame.Values["volume"] = 8;
        foreach ((SmsOption option, string key, string _, string[] _) in FakeGame.Options)
        {
            fixed (byte* name = NativeText.Bytes(key))
            {
                option.OnChange((SmsMod*)1, name, option.User);
            }
        }

        Assert.Equal((8, 1), (volume, presses));
        Assert.Contains("failed as broken changed", Assert.Single(FakeGame.Lines));
    }
}
