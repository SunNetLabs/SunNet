using SunNet.Hosting;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>What a mod is told, what it answers, and that none of its exceptions gets to the game.</summary>
[Collection("The one game")]
public sealed class RuntimeTests : IDisposable
{
    public void Dispose() => ModRuntime.Unload();

    [Fact]
    public unsafe void HandlersReadChangeAndCancel()
    {
        GameObject source = default;
        Assert.Equal(0, FakeGame.Load(new TestMod(() => Events.PlayerDamage += e =>
        {
            source = e.Source;
            e.Amount *= 2;
            if (e.Underwater)
            {
                e.Cancel();
            }
        })));

        var damage = new SmsEvDamage { Amount = 3, Source = 42 };
        Assert.False(FakeGame.Send(EventId.PlayerDamage, &damage));
        Assert.Equal(6, damage.Amount);
        Assert.Equal(new GameObject(42), source);
        damage.Underwater = 1;
        Assert.True(FakeGame.Send(EventId.PlayerDamage, &damage));
    }

    [Fact]
    public unsafe void ExceptionsAreLoggedAndTheAnswerKept()
    {
        _ = FakeGame.Load(new TestMod(() => Events.GameOver += e =>
        {
            e.Cancel();
            throw new InvalidOperationException("100% broken");
        }));
        for (int i = 0; i < 20; i++)
        {
            Assert.True(FakeGame.Send(EventId.GameOver));
        }

        Assert.Equal(6, FakeGame.Lines.Count);
        Assert.Contains("100%% broken", FakeGame.Lines[0]);
        Assert.Contains("keeps failing", FakeGame.Lines[5]);
    }

    [Fact]
    public unsafe void HandlersAreRemoved()
    {
        int heard = 0;
        GameEventHandler<ShutdownEvent> handler = _ => heard++;
        IDisposable? late = null;
        _ = FakeGame.Load(new TestMod(() =>
        {
            Events.Shutdown += handler;
            Events.Shutdown += handler;
            late = Events.Subscribe(handler, EventPriority.Late);
        }));
        _ = FakeGame.Send(EventId.Shutdown);
        Assert.Equal(3, heard);
        Events.Shutdown -= handler;
        late!.Dispose();
        late.Dispose();
        _ = FakeGame.Send(EventId.Shutdown);
        Assert.Equal(4, heard);
        ModRuntime.Unload();
        Assert.Empty(FakeGame.Handlers);
    }

    [Fact]
    public unsafe void TextIsGivenToTheGame()
    {
        _ = FakeGame.Load(new TestMod(() => Events.SaveStateRequest += e => e.Reason = e.Reason is null ? "Pas à l'étage" : null));
        SmsEvSaveState request = default;
        _ = FakeGame.Send(EventId.SaveStateRequest, &request);
        Assert.Equal("Pas à l'étage", NativeText.Read(request.Reason));
        _ = FakeGame.Send(EventId.SaveStateRequest, &request);
        Assert.True(request.Reason is null);
    }

    [Fact]
    public unsafe void AMarioPutSomewhereIsPutThere()
    {
        _ = FakeGame.Load(new TestMod(() => Events.PlayerSpawn += e => e.Position = new(1, 2, 3)));
        SmsEvPlayerSpawn spawn = default;
        _ = FakeGame.Send(EventId.PlayerSpawn, &spawn);
        Assert.Equal(1, spawn.HasPosition);
        Assert.Equal(new(1, 2, 3), spawn.Position);
    }

    [Fact]
    public void AModThatFailsIsRefused()
    {
        Assert.Equal(1, FakeGame.Load(new TestMod(() =>
        {
            Events.Tick += _ => { };
            throw new InvalidOperationException("no");
        })));
        Assert.Empty(FakeGame.Handlers);
        Assert.Contains("could not be loaded", Assert.Single(FakeGame.Lines));
    }

    /// <summary>The player switches a mod off and on in the Mods menu, and its library stays loaded between the two.</summary>
    [Fact]
    public unsafe void AModIsLoadedAgainInTheSameLibrary()
    {
        int ticks = 0;
        for (int i = 0; i < 2; i++)
        {
            ModRuntime.GuardThreads();
            Assert.Equal(0, FakeGame.Load(new TestMod(() => Events.Shutdown += _ => ticks++)));
            _ = FakeGame.Send(EventId.Shutdown);
            ModRuntime.Unload();
            Assert.Empty(FakeGame.Handlers);
        }

        Assert.Equal(2, ticks);
    }

    [Fact]
    public void AnOlderGameIsRefused()
    {
        Assert.Equal(1, FakeGame.Load(new TestMod(() => Assert.Fail("loaded")), 7));
        Assert.Contains("update the game", Assert.Single(FakeGame.Lines));
    }

    private static unsafe void Frame() => _ = FakeGame.Send(EventId.Frame);

    [Fact]
    public void AwaitsComeBackToTheGamesThread()
    {
        bool back = false;
        Exception? elsewhere = null;
        async Task Work()
        {
            elsewhere = await Task.Run(() => Record.Exception(() => _ = Mod.Id));
            back = GameThread.IsCurrent;
        }

        Task? work = null;
        _ = FakeGame.Load(new TestMod(() => work = Work()));
        for (int i = 0; i < 1000 && !work!.IsCompleted; i++)
        {
            Thread.Sleep(5);
            Frame();
        }

        Assert.True(back);
        Assert.IsType<InvalidOperationException>(elsewhere);
    }
}
