using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>What the game is doing, and the player's progress.</summary>
public static unsafe class Game
{
    private const uint LivesFlag = 0x20001;
    private const uint CoinsFlag = 0x40002;

    /// <summary>What the game is showing.</summary>
    public static GameMode Mode => (GameMode)State().Mode;

    /// <summary>The stage, or <see cref="Area.None"/>.</summary>
    public static Area Area => (Area)State().Area;

    /// <summary>The episode of the stage, from 0, or -1.</summary>
    public static int Episode => State().Episode;

    /// <summary>A stage is loaded and Mario is there.</summary>
    public static bool IsStageReady => State().StageReady != 0;

    /// <summary>The pause menu, the map or a save screen is up: the stage stands still.</summary>
    public static bool IsPaused => State().Paused != 0;

    /// <summary>The frames since the game started.</summary>
    public static uint Frame => State().Frame;

    /// <summary>The ticks since the stage loaded.</summary>
    public static uint Tick => State().Tick;

    /// <summary>How many ticks a stage has a second: 30, 60 or 120, as the player set it.</summary>
    public static int TicksPerSecond => State().TicksPerSecond;

    /// <summary>The seconds since the game started. They go on through pauses and loading.</summary>
    public static double Time => Table->Core->Time();

    /// <summary>The save file played, 0 to 2, or -1.</summary>
    public static int SaveFile => State().SaveFile;

    /// <summary>The game is Super Mario Eclipse, whose stages and flags have other numbers.</summary>
    public static bool IsEclipse => State().Eclipse != 0;

    /// <summary>The world whose episode select is up, and the episode its cursor is on, or null.</summary>
    public static (Area World, int Episode)? EpisodeSelect
    {
        get
        {
            SmsGameState state = State();
            return state.SelectArea < 0 ? null : ((Area)state.SelectArea, state.SelectEpisode);
        }
    }

    /// <summary>The coins Mario has in the stage.</summary>
    public static int Coins
    {
        get => Table->Game->Coins();
        set => SetFlag(CoinsFlag, value);
    }

    /// <summary>Mario's lives.</summary>
    public static int Lives
    {
        get => Table->Game->Lives();
        set => SetFlag(LivesFlag, value);
    }

    /// <summary>The Shines of the file.</summary>
    public static int Shines => Table->Game->Shines();

    /// <summary>The blue coins of the file.</summary>
    public static int BlueCoins => Table->Game->BlueCoins();

    /// <summary>The parts of the game's HUD hidden now, by this mod or anything else.</summary>
    public static HudParts HiddenHud => (HudParts)Table->Game->HudHidden();

    /// <summary>The version of the game's mod API. A mod loads from 1.8 on: ask before using what came later.</summary>
    public static Version ApiVersion => new(Table->Major, Table->Minor);

    /// <summary>The build of the game: its commit.</summary>
    public static string Build => NativeText.Read(Table->Core->GameBuild()) ?? "";

    /// <summary>The build and the platform the game's own objects are laid out for.</summary>
    public static string NativeBuild => NativeText.Read(Table->Native->Build()) ?? "";

    /// <summary>The size of the game's pointers, in bytes.</summary>
    public static int PointerSize => Table->Core->PointerSize();

    /// <summary>Hides parts of the game's HUD, across stages, until this mod is unloaded.</summary>
    /// <param name="parts">All the parts this mod hides: none shows them again.</param>
    public static void HideHud(HudParts parts)
    {
        Undo.Note(nameof(HideHud), static () => HideHud(HudParts.None));
        Table->Game->SetHudHidden(Self, (uint)parts);
    }

    /// <summary>Shows a picture of the mod in place of one of the HUD's, from its next drawing on, until this mod is unloaded. Mod API 1.9.</summary>
    /// <param name="pane">The name of the HUD's: "c_ic" is the coin of the counter, "s_ic" the Shine, "d_ic" the blue coin.</param>
    /// <param name="rgba">The red, green, blue and alpha of each pixel, from the top left. Empty for the game's own again, from the next stage.</param>
    /// <param name="width">Its width: a power of two, 4 to 256.</param>
    /// <param name="height">Its height: a power of two, 4 to 256.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool SetHudPicture(string pane, ReadOnlySpan<byte> rgba, int width = 0, int height = 0)
    {
        Need(Table->Parts);
        if (!rgba.IsEmpty)
        {
            Pixels.Check(rgba, width, height);
            Undo.Note((nameof(SetHudPicture), pane), () => SetHudPicture(pane, []));
        }

        fixed (byte* text = NativeText.Bytes(pane))
        fixed (byte* pixels = rgba)
        {
            return Table->Parts->HudPicture(text, pixels, width, height) != 0;
        }
    }

    /// <summary>Has FLUDD say something in his balloon, with his voice, whether Mario has him or not. Mod API 1.9.</summary>
    /// <param name="text">What: plain letters without accents, 3 lines of about 30, cut with '\n'.</param>
    /// <param name="time">How long it stays, or null for as long as the game's own would.</param>
    /// <returns>False when he cannot now: the game itself has him talk, or no stage is played. Ask again later.</returns>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool FluddSays(string text, TimeSpan? time = null)
    {
        Need(Table->Game, &Table->Game->FluddSays);
        fixed (byte* words = NativeText.Bytes(text))
        {
            return Table->Game->FluddSays(words, (float)(time?.TotalSeconds ?? 0)) != 0;
        }
    }

    /// <summary>Whether the file has a Shine.</summary>
    /// <param name="shine">Its number, 0 to 119.</param>
    public static bool HasShine(int shine) => Table->Game->HasShine(shine) != 0;

    /// <summary>Leaves for another stage, as a pipe would.</summary>
    /// <param name="area">The stage.</param>
    /// <param name="episode">The episode, from 0.</param>
    /// <returns>False when no stage is played.</returns>
    public static bool Warp(Area area, int episode = 0) => Table->Game->Warp((int)area, episode) != 0;

    /// <summary>A flag of the save file: the game keeps all of the player's progress in them.</summary>
    /// <param name="id">Its number.</param>
    public static int GetFlag(uint id) => Table->Game->FlagGet(id);

    /// <summary>Changes a flag of the save file.</summary>
    /// <param name="id">Its number.</param>
    /// <param name="value">Its value.</param>
    public static void SetFlag(uint id, int value) => Table->Game->FlagSet(id, value);

    /// <summary>One of the game's own objects, by the name of its variable: "gpMarioOriginal", "gpMarDirector", "gpCamera", "gpMap"...</summary>
    /// <param name="name">The name.</param>
    /// <returns>Its address, 0 for none.</returns>
    public static nint FindNative(string name)
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            return (nint)Table->Native->Get(text);
        }
    }

    private static SmsGameState State()
    {
        var state = new SmsGameState { Size = (uint)sizeof(SmsGameState) };
        Table->Game->State(&state);
        return state;
    }
}
