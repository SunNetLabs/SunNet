using System.Numerics;
using SunNet.Hosting;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Plays sounds: the game's and the mod's own.</summary>
public static unsafe class Sound
{
    /// <summary>Plays a sound of the menus.</summary>
    /// <param name="sound">The sound. The game's other MSD_SE_SY_ numbers are good too.</param>
    public static void Play(SystemSound sound) => Table->Audio->PlaySystemSound((uint)sound);

    /// <summary>Plays a sound of the game somewhere in the world.</summary>
    /// <param name="id">The game's number for it (MSD_SE_).</param>
    /// <param name="position">Where.</param>
    public static void Play(uint id, Vector3 position) => Table->Audio->PlaySoundAt(id, &position);

    /// <summary>Plays a sound of the mod's own.</summary>
    /// <param name="clip">The sound.</param>
    /// <param name="volume">How loud: 1 as recorded.</param>
    public static bool Play(SoundClip clip, float volume = 1)
    {
        ArgumentNullException.ThrowIfNull(clip);
        fixed (short* samples = clip.Samples.Span)
        {
            return Table->Audio->PlayClip(samples, clip.Samples.Length, clip.Rate, volume) != 0;
        }
    }

    /// <summary>Plays music of the mod's own in place of the game's, over and over, until <see cref="StopMusic"/>. It waits while the game is paused. Mod API 1.9.</summary>
    /// <param name="clip">The music. The same again goes on where it is, at the new volume.</param>
    /// <param name="volume">How loud: 1 as recorded.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool PlayMusic(MusicClip clip, float volume = 1)
    {
        ArgumentNullException.ThrowIfNull(clip);
        Need(Table->Audio, &Table->Audio->PlayMusic);
        Undo.Note(nameof(PlayMusic), StopMusic);
        fixed (short* samples = clip.Samples.Span)
        {
            return Table->Audio->PlayMusic(samples, clip.Samples.Length / MusicClip.Channels, clip.Rate, clip.LoopStart, volume) != 0;
        }
    }

    /// <summary>Stops the music of a mod: the game's own is heard again. Mod API 1.9.</summary>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static void StopMusic()
    {
        Need(Table->Audio, &Table->Audio->PlayMusic);
        _ = Table->Audio->PlayMusic(null, 0, 0, 0, 0);
    }
}
