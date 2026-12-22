using SunNet.Native;

namespace SunNet;

/// <summary>A sound of the mod's own, in mono.</summary>
/// <param name="samples">Its samples, 16 bits each.</param>
/// <param name="rate">How many it has a second.</param>
public sealed class SoundClip(ReadOnlyMemory<short> samples, int rate)
{
    /// <summary>Its samples.</summary>
    public ReadOnlyMemory<short> Samples { get; } = samples;

    /// <summary>How many samples it has a second.</summary>
    public int Rate { get; } = rate;

    /// <summary>How long it is.</summary>
    public TimeSpan Length => TimeSpan.FromSeconds((double)Samples.Length / Rate);

    /// <summary>Loads a WAV file of 16 bits. Its channels are mixed into one.</summary>
    /// <param name="path">Its path in the mod's folder: "assets/jump.wav".</param>
    /// <exception cref="InvalidDataException">It is no such file.</exception>
    public static SoundClip Load(string path) => Read(File.ReadAllBytes(Path.Combine(Mod.Folder, path)));

    /// <summary>Reads a WAV file of 16 bits. Its channels are mixed into one.</summary>
    /// <param name="wav">What is in the file.</param>
    /// <exception cref="InvalidDataException">It is no such file.</exception>
    public static SoundClip Read(ReadOnlySpan<byte> wav)
    {
        (short[] mixed, int channels, int rate) = WavFile.Read(wav);
        var samples = new short[mixed.Length / channels];
        for (int i = 0; i < samples.Length; i++)
        {
            int sum = 0;
            for (int channel = 0; channel < channels; channel++)
            {
                sum += mixed[(i * channels) + channel];
            }

            samples[i] = (short)(sum / channels);
        }

        return new SoundClip(samples, rate);
    }
}
