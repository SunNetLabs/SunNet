using SunNet.Hosting;

namespace SunNet.Tests;

/// <summary>Events and services from a mod to another.</summary>
[Collection("The one game")]
public sealed class ModMessagesTests : IDisposable
{
    private static readonly CustomEvent<Score> Scored = new("tests.scored");

    public void Dispose() => ModRuntime.Unload();

    [Fact]
    public void HandlersChangeAndCancelACustomEvent()
    {
        bool seen = false;
        _ = FakeGame.Load(new TestMod(() =>
        {
            Scored.Subscribe(e => e.Data.Points *= 2);
            Scored.Subscribe(
                e =>
                {
                    if (e.Data.Points > 100)
                    {
                        e.Cancel();
                    }
                },
                EventPriority.Late);
            Scored.Subscribe(e => seen = e.IsCancelled, EventPriority.Monitor);
        }));
        var score = new Score { Points = 30 };
        Assert.False(Scored.Raise(ref score));
        Assert.Equal(60, score.Points);
        Assert.False(seen);
        Assert.True(Scored.Raise(ref score));
        Assert.True(seen);
    }

    [Fact]
    public void AnEventOfAnotherShapeIsRefused()
    {
        bool called = false;
        _ = FakeGame.Load(new TestMod(() => Scored.Subscribe(_ => called = true)));
        Assert.False(new CustomEvent<byte>("tests.scored").Raise(1));
        Assert.False(called);
        Assert.Contains("carries 1 bytes", Assert.Single(FakeGame.Lines));
    }

    [Fact]
    public void AServiceIsFoundByNameAndVersion()
    {
        _ = FakeGame.Load(new TestMod(() => Services.Provide("tests.score", 2, new Score { Points = 5 })));
        Assert.Equal(5L, Services.Require<Score>("tests.score", 1)?.Points);
        Assert.Null(Services.Require<Score>("tests.score", 3));
        Assert.Null(Services.Require<Score>("tests.other", 1));
    }

    private struct Score
    {
        public long Points;
    }
}
