using System.Text;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>Names the game took from files, in either of the encodings players write them in.</summary>
public sealed unsafe class NativeTextTests
{
    private const int Size = 12;

    [Theory]
    [InlineData("Îles")]
    [InlineData("Star Road")]
    [InlineData("")]
    public void ReadsBothEncodings(string name)
    {
        Assert.Equal(name, Read(Encoding.UTF8.GetBytes(name)));
        Assert.Equal(name, Read(Encoding.Latin1.GetBytes(name)));
    }

    [Fact]
    public void KeepsTheLastLetterOfAFullField() => Assert.Equal("Le bon café", Read(Encoding.Latin1.GetBytes("Le bon café")));

    [Fact]
    public void LeavesOutALetterTheGameCut()
    {
        // The game keeps one byte of the last letter's two.
        Assert.Equal("Forêt du b", Read(Encoding.UTF8.GetBytes("Forêt du bé")[..(Size - 1)]));
    }

    private static string Read(byte[] text)
    {
        byte[] field = new byte[Size];
        text.CopyTo(field, 0);
        fixed (byte* start = field)
        {
            string read = NativeText.ReadFromFile(start, Size);
            if (text.Length < Size - 1)
            {
                Assert.Equal(read, NativeText.ReadFromFile(start));
            }

            return read;
        }
    }
}
