using System.Numerics;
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
}
