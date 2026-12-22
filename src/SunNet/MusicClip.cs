using SunNet.Native;

namespace SunNet;

/// <summary>Music of the mod's own, in stereo, for <see cref="Sound.PlayMusic"/>.</summary>
public sealed class MusicClip
{
    internal const int Channels = 2;

    /// <summary>Makes music from samples.</summary>
    /// <param name="samples">The samples, 16 bits each: left, right, left, right...</param>
    /// <param name="rate">How many pairs of them it has a second.</param>
    /// <param name="loopStart">The pair it goes on from after its end.</param>
    public MusicClip(ReadOnlyMemory<short> samples, int rate, int loopStart = 0)
    {
        if (samples.Length % Channels != 0)
        {
            throw new ArgumentException("Each sample of the left goes with one of the right.", nameof(samples));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rate);
        ArgumentOutOfRangeException.ThrowIfNegative(loopStart);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(loopStart, samples.Length / Channels);
        Samples = samples;
        Rate = rate;
        LoopStart = loopStart;
    }

    /// <summary>Its samples: left, right, left, right...</summary>
    public ReadOnlyMemory<short> Samples { get; }

    /// <summary>How many pairs of samples it has a second.</summary>
    public int Rate { get; }

    /// <summary>The pair of samples it goes on from after its end.</summary>
    public int LoopStart { get; }

    /// <summary>How long it is.</summary>
    public TimeSpan Length => TimeSpan.FromSeconds((double)Samples.Length / Channels / Rate);

    /// <summary>Loads a WAV file of 16 bits, mono or stereo.</summary>
    /// <param name="path">Its path in the mod's folder: "assets/beach.wav".</param>
    /// <param name="loopStart">The place it goes on from after its end, counted in samples of one side.</param>
    /// <exception cref="InvalidDataException">It is no such file.</exception>
    public static MusicClip Load(string path, int loopStart = 0) => Read(File.ReadAllBytes(Path.Combine(Mod.Folder, path)), loopStart);

    /// <summary>Reads a WAV file of 16 bits, mono or stereo.</summary>
    /// <param name="wav">What is in the file.</param>
    /// <param name="loopStart">The place it goes on from after its end, counted in samples of one side.</param>
    /// <exception cref="InvalidDataException">It is no such file.</exception>
    public static MusicClip Read(ReadOnlySpan<byte> wav, int loopStart = 0)
    {
        (short[] samples, int channels, int rate) = WavFile.Read(wav);
        return channels switch
        {
            1 => new MusicClip(Twice(samples), rate, loopStart),
            Channels => new MusicClip(samples, rate, loopStart),
            _ => throw new InvalidDataException($"This WAV file has {channels} channels: music has one or two."),
        };
    }

    private static short[] Twice(short[] samples)
    {
        var both = new short[samples.Length * Channels];
        for (int i = 0; i < both.Length; i++)
        {
            both[i] = samples[i / Channels];
        }

        return both;
    }
}
