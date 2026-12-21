using System.Numerics;
using SunNet.Engine;

namespace SunNet.Tests;

/// <summary>What the game keeps in its own way, and C# in another.</summary>
public sealed class GameValueTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 0x4000)]
    [InlineData(-90, -0x4000)]
    [InlineData(180, -0x8000)]
    [InlineData(370, 1820)]
    [InlineData(-725, -910)]
    public void AnglesAreOfSixteenBits(float degrees, short angle)
    {
        Assert.Equal(angle, GameAngle.FromDegrees(degrees));
        Assert.Equal(angle, GameAngle.FromRadians(degrees * MathF.PI / 180));
        Assert.InRange(MathF.Abs(MathF.IEEERemainder(GameAngle.ToDegrees(angle) - degrees, 360)), 0, 0.01f);
        Assert.Equal(GameAngle.ToDegrees(angle) * MathF.PI / 180, GameAngle.ToRadians(angle), 0.0001f);
    }

    [Fact]
    public unsafe void TextsAreInShiftJis()
    {
        CString text = "マリオ";
        Assert.Equal([0x83, 0x7D, 0x83, 0x8A, 0x83, 0x49, 0], new ReadOnlySpan<byte>((void*)text.Address, 7).ToArray());
        Assert.Equal("マリオ", (string?)text);
        Assert.Equal(text, (CString)"マリオ");
        Assert.Equal(default, (CString)(string?)null);
        Assert.Null((string?)default(CString));
    }

    [Fact]
    public void AMatrixMovesAPointAsThatOfDotNet()
    {
        Matrix4x4 there = Matrix4x4.CreateScale(2) * Matrix4x4.CreateRotationY(1) * Matrix4x4.CreateTranslation(10, 20, 30);
        Matrix34 game = there;
        Assert.Equal(new Vector3(10, 20, 30), game.Position);
        Assert.Equal(there, (Matrix4x4)game);

        var point = new Vector4(1, 2, 3, 1);
        Assert.Equal(Vector3.Transform(new Vector3(1, 2, 3), there).X, Vector4.Dot(game.X, point), 0.0001f);
        game.Position = Vector3.One;
        Assert.Equal(Vector3.One, ((Matrix4x4)game).Translation);
    }

    [Fact]
    public void NoNameIsInBothLibraries()
    {
        // A mod uses the two together: a name in both would have to be written in full.
        IEnumerable<string> easy = typeof(Mod).Assembly.GetExportedTypes().Where(t => t is { Namespace: "SunNet", IsNested: false }).Select(t => t.Name);
        IEnumerable<string> engine = typeof(GameClass).Assembly.GetExportedTypes().Where(t => t is { Namespace: "SunNet.Engine", IsNested: false }).Select(t => t.Name);
        Assert.Empty(easy.Intersect(engine));
    }
}
