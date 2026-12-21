using System.Numerics;
using System.Text;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The worlds of the game, their episodes and their cutscenes. Any stage of a world names it.</summary>
public static unsafe class World
{
    private const int NameSize = 256;

    /// <summary>A cutscene or a talk is on.</summary>
    public static bool IsCutscenePlaying => Table->World->CutscenePlaying() != 0;

    /// <summary>What a stage is.</summary>
    /// <param name="area">The stage.</param>
    public static AreaKind KindOf(Area area) => (AreaKind)Table->World->AreaKind((int)area);

    /// <summary>The world of a stage, by the stage the plaza leads into.</summary>
    /// <param name="area">The stage.</param>
    public static Area WorldOf(Area area) => (Area)Table->World->WorldOf((int)area);

    /// <summary>How many episodes a world has.</summary>
    /// <param name="area">The world.</param>
    public static int CountEpisodes(Area area) => Table->World->EpisodeCount((int)area);

    /// <summary>The Shine of an episode, or null.</summary>
    /// <param name="area">The world.</param>
    /// <param name="episode">The episode, from 0.</param>
    public static int? ShineOf(Area area, int episode)
    {
        int shine = Table->World->EpisodeShine((int)area, episode);
        return shine < 0 ? null : shine;
    }

    /// <summary>The world and the episode whose Shine this is, or null for the other Shines.</summary>
    /// <param name="shine">The Shine, 0 to 119.</param>
    public static (Area World, int Episode)? EpisodeOf(int shine)
    {
        int area = -1;
        int episode = Table->World->ShineEpisode(shine, &area);
        return episode < 0 ? null : ((Area)area, episode);
    }

    /// <summary>The episode the episode select offers first, or null.</summary>
    /// <param name="area">The world.</param>
    public static int? NextEpisode(Area area)
    {
        int episode = Table->World->NextEpisode((int)area);
        return episode < 0 ? null : episode;
    }

    /// <summary>The name of an episode. Empty when it has none, and while the game starts: not in OnLoad.</summary>
    /// <param name="area">The world.</param>
    /// <param name="episode">The episode, from 0.</param>
    public static string EpisodeName(Area area, int episode)
    {
        byte* name = stackalloc byte[NameSize];
        int length = Table->World->EpisodeName((int)area, episode, name, NameSize);
        return length <= 0 ? "" : Encoding.UTF8.GetString(name, Math.Min(length, NameSize - 1));
    }

    /// <summary>Gives an episode another name, until this mod is unloaded.</summary>
    /// <param name="area">The world.</param>
    /// <param name="episode">The episode, from 0.</param>
    /// <param name="name">The name, in one line, or null for the game's own.</param>
    public static bool SetEpisodeName(Area area, int episode, string? name)
    {
        Undo.Note((nameof(SetEpisodeName), area, episode), () => SetEpisodeName(area, episode, null));
        fixed (byte* text = NativeText.Bytes(name))
        {
            return Table->World->SetEpisodeName(Self, (int)area, episode, text) != 0;
        }
    }

    /// <summary>Whether the stage has a camera cutscene.</summary>
    /// <param name="name">Its name, as <see cref="Events.Cutscene"/> gives it.</param>
    public static bool HasCutscene(string name)
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            return Table->World->HasCutscene(text) != 0;
        }
    }

    /// <summary>Plays a camera cutscene of the stage.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="focus">What it is centred on, null for as it was made.</param>
    /// <param name="frames">How long it lasts, -1 for as long as it is.</param>
    /// <returns>Whether it is on its way.</returns>
    public static bool PlayCutscene(string name, Vector3? focus = null, int frames = -1)
    {
        Vector3 at = focus.GetValueOrDefault();
        fixed (byte* text = NativeText.Bytes(name))
        {
            return Table->World->PlayCutscene(text, focus is null ? null : &at, frames) != 0;
        }
    }
}
