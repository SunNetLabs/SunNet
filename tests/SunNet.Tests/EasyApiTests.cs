using System.Buffers.Binary;
using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>What the easy side of the library makes of what it is given.</summary>
[Collection("The one game")]
public sealed unsafe class EasyApiTests : IDisposable
{
    public EasyApiTests() => _ = FakeGame.Load(new TestMod(() => { }));

    public void Dispose() => ModRuntime.Unload();

    [Fact]
    public void CommandsGoToThePlayersChosen()
    {
        Assert.True(Net.Everyone.Except(3).Sticky().After(TimeSpan.FromSeconds(1.5)).Banner("Go!", new Color(0x112233FF)));
        (uint to, SmsCmd command, string? text) = Assert.Single(FakeGame.Commands);
        Assert.Equal(0xF7u, to);
        Assert.Equal("Go!", text);
        Assert.Equal((uint)NetCommandType.Banner, command.Type);
        Assert.Equal((uint)NetCommandOptions.Sticky, command.Flags);
        Assert.Equal(1500u, command.DelayMs);
        Assert.Equal(0x112233FF, command.I[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => Net.Only(8));
    }

    [Fact]
    public void ObjectCommandsCarryTheirNumbers()
    {
        Assert.True(Net.Only(1).And(2).MoveObject(ObjectFilter.OfKind("normallift").At(1), new Vector3(1, 2, 3), 90, TimeSpan.FromSeconds(4)));
        (uint to, SmsCmd command, string? text) = Assert.Single(FakeGame.Commands);
        Assert.Equal(0b110u, to);
        Assert.Equal("normallift", text);
        Assert.Equal([0, -1, 1, (int)NetObjectAction.Move], new ReadOnlySpan<int>(command.I, 4));
        Assert.Equal([1, 2, 3, 90], new ReadOnlySpan<float>(command.F, 4));
        Assert.Equal(4, command.F2[0]);
    }

    [Fact]
    public void FilesAreReadBack()
    {
        Assert.Null(ModFiles.Own.ReadText("best.txt"));
        Assert.True(ModFiles.Own.WriteText("best.txt", "3 étoiles"));
        Assert.Equal("3 étoiles", ModFiles.Own.ReadText("best.txt"));
        Assert.Null(ModFiles.OfSaveFile(0).Read("best.txt"));
        Assert.True(ModFiles.Current.Write("empty", []));
        Assert.Empty(ModFiles.Current.Read("empty")!);
        Assert.True(ModFiles.Own.Delete("best.txt"));
        Assert.False(ModFiles.Own.Delete("best.txt"));
    }

    [Fact]
    public void MatricesGoBothWays()
    {
        Matrix4x4 place = Matrix4x4.CreateRotationY(0.5f) * Matrix4x4.CreateTranslation(10, 20, 30);
        using var mesh = new Mesh([default, default, default]);
        Assert.True(mesh.Draw(place));

        // The game has the place in the last column.
        Assert.Equal((10, 20, 30), (FakeGame.Place[3], FakeGame.Place[7], FakeGame.Place[11]));
        Assert.Equal(place, Models.PlaceOf(ModelFrame.Back));
        Assert.Equal(Matrix4x4.Identity, Models.PlaceOf(ModelFrame.World));
        Assert.Throws<ArgumentException>(() => new Mesh([default]));
    }

    [Fact]
    public void AWavFileIsMixedIntoOneChannel()
    {
        SoundClip clip = SoundClip.Read(Wav(2, 16, [100, 300, -50, -150]));
        Assert.Equal([200, -100], clip.Samples.ToArray());
        Assert.Equal(22050, clip.Rate);
        Assert.Throws<InvalidDataException>(() => SoundClip.Read(Wav(1, 8, [1])));
        Assert.Throws<InvalidDataException>(() => SoundClip.Read("not a sound"u8));
    }

    [Fact]
    public void MusicHasTwoChannels()
    {
        MusicClip stereo = MusicClip.Read(Wav(2, 16, [100, 300, -50, -150]), loopStart: 1);
        Assert.Equal([100, 300, -50, -150], stereo.Samples.ToArray());
        Assert.Equal((22050, 1), (stereo.Rate, stereo.LoopStart));
        Assert.Equal([7, 7, 8, 8], MusicClip.Read(Wav(1, 16, [7, 8])).Samples.ToArray());
        Assert.Throws<InvalidDataException>(() => MusicClip.Read(Wav(3, 16, [1, 2, 3])));
        Assert.Throws<ArgumentException>(() => new MusicClip(new short[3], 22050));
    }

    [Fact]
    public void ABodyGoesWithItsStage()
    {
        Vector3[] triangle = [Vector3.Zero, Vector3.UnitZ, Vector3.UnitX];
        var first = new SolidBody(triangle);
        var second = new SolidBody(triangle);
        Assert.True(first.Place(Matrix4x4.Identity));
        first.Dispose();
        first.Dispose();
        Assert.Equal([2u], FakeGame.Solid);
        SmsEvStageLoading loading = default;
        _ = FakeGame.Send(EventId.StageLoading, &loading);
        Assert.Empty(FakeGame.Solid);
        Assert.True(second.IsGone);
        Assert.False(second.Place(Matrix4x4.Identity) || second.Hide() || second.IsStoodOn());

        // Those of a mod that is loaded again go too.
        _ = new SolidBody(triangle);
        ModRuntime.Unload();
        Assert.Empty(FakeGame.Solid);
        _ = FakeGame.Load(new TestMod(() => { }));
        var third = new SolidBody(triangle);
        _ = FakeGame.Send(EventId.StageLoading, &loading);
        Assert.True(third.IsGone);
    }

    [Fact]
    public void AColorHasItsPartsInOrder()
    {
        var color = new Color(1, 2, 3, 4);
        Assert.Equal(0x01020304u, color.Rgba);
        Assert.Equal((1, 2, 3, 4), (color.R, color.G, color.B, color.A));
        Assert.Equal(0x010203FFu, color.WithAlpha(255).Rgba);
    }

    [Fact]
    public void JapaneseNamesAreRead()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The names are read by Windows.");
        fixed (byte* name = GameText.Bytes("マリオ Mario"))
        {
            Assert.Equal("\u0083}\u0083\u008A", System.Text.Encoding.Latin1.GetString(name, 4));
            Assert.Equal("マリオ Mario", GameText.Read(name));
        }
    }

    // An odd chunk before the sound: the next one starts at an even place.
    private static byte[] Wav(short channels, short bits, short[] samples)
    {
        var file = new List<byte>();
        file.AddRange("RIFF\0\0\0\0WAVELIST\u0003\0\0\0abc\0fmt \u0010\0\0\0"u8);
        var format = new byte[16];
        BinaryPrimitives.WriteInt16LittleEndian(format, 1);
        BinaryPrimitives.WriteInt16LittleEndian(format.AsSpan(2), channels);
        BinaryPrimitives.WriteInt32LittleEndian(format.AsSpan(4), 22050);
        BinaryPrimitives.WriteInt16LittleEndian(format.AsSpan(14), bits);
        file.AddRange(format);
        file.AddRange("data"u8);
        file.AddRange(BitConverter.GetBytes(samples.Length * 2));
        file.AddRange(samples.SelectMany(BitConverter.GetBytes));
        return [.. file];
    }
}
