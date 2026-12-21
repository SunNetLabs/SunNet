using System.Buffers.Binary;

namespace SunNet;

/// <summary>A sound of the mod's own, in mono.</summary>
/// <param name="samples">Its samples, 16 bits each.</param>
/// <param name="rate">How many it has a second.</param>
public sealed class SoundClip(ReadOnlyMemory<short> samples, int rate)
{
    private const int Pcm = 1;
    private const int Extensible = 0xFFFE;
    private const int ChunkHeader = 8;
    private const int FormatSize = 16;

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
        if (wav.Length < 12 || !wav[..4].SequenceEqual("RIFF"u8) || !wav[8..12].SequenceEqual("WAVE"u8))
        {
            throw new InvalidDataException("This is no WAV file.");
        }

        int channels = 0, rate = 0;
        for (int at = 12; at + ChunkHeader <= wav.Length;)
        {
            ReadOnlySpan<byte> name = wav.Slice(at, 4);
            ReadOnlySpan<byte> chunk = wav[(at + ChunkHeader)..];
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(wav[(at + 4)..]);

            // A file still being written, or cut, says more than it has.
            chunk = chunk[..(int)Math.Min(size, (uint)chunk.Length)];
            if (name.SequenceEqual("fmt "u8) && chunk.Length >= FormatSize)
            {
                int format = BinaryPrimitives.ReadUInt16LittleEndian(chunk);
                int bits = BinaryPrimitives.ReadUInt16LittleEndian(chunk[14..]);
                channels = BinaryPrimitives.ReadUInt16LittleEndian(chunk[2..]);
                rate = BinaryPrimitives.ReadInt32LittleEndian(chunk[4..]);
                if (format is not (Pcm or Extensible) || bits != 16 || channels == 0 || rate <= 0)
                {
                    throw new InvalidDataException("This WAV file is not of 16 bits PCM.");
                }
            }
            else if (name.SequenceEqual("data"u8) && channels > 0)
            {
                return new SoundClip(Mix(chunk, channels), rate);
            }

            // Chunks start at even places.
            at += ChunkHeader + chunk.Length + (chunk.Length & 1);
        }

        throw new InvalidDataException("This WAV file has no sound.");
    }

    private static short[] Mix(ReadOnlySpan<byte> data, int channels)
    {
        var samples = new short[data.Length / 2 / channels];
        for (int i = 0; i < samples.Length; i++)
        {
            int sum = 0;
            for (int channel = 0; channel < channels; channel++)
            {
                sum += BinaryPrimitives.ReadInt16LittleEndian(data[(((i * channels) + channel) * 2)..]);
            }

            samples[i] = (short)(sum / channels);
        }

        return samples;
    }
}
