using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace SunNet.Native;

/// <summary>WAV files of 16 bits.</summary>
internal static class WavFile
{
    private const int Pcm = 1;
    private const int Extensible = 0xFFFE;
    private const int ChunkHeader = 8;
    private const int FormatSize = 16;

    /// <summary>The samples of a file, those of its channels in turn.</summary>
    /// <exception cref="InvalidDataException">It is no such file.</exception>
    public static (short[] Samples, int Channels, int Rate) Read(ReadOnlySpan<byte> wav)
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
                int whole = chunk.Length / (channels * sizeof(short)) * channels;
                return (MemoryMarshal.Cast<byte, short>(chunk)[..whole].ToArray(), channels, rate);
            }

            // Chunks start at even places.
            at += ChunkHeader + chunk.Length + (chunk.Length & 1);
        }

        throw new InvalidDataException("This WAV file has no sound.");
    }
}
