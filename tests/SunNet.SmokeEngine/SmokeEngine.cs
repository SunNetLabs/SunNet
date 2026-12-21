using System.Diagnostics;
using System.Numerics;
using SunNet.Engine;
using SunNet.SmokeMod;

namespace SunNet.SmokeEngine;

/// <summary>Uses the game's own objects from C#.</summary>
public sealed class SmokeEngine : Mod
{
    private const Area NextArea = (Area)2;

    private readonly List<CircleCoin> _circle = [];
    private int _ticks;
    private int _stages;
    private Area? _area;
    private Broken? _broken;
    private BrokenChild? _child;
    private TakenOver? _over;
    private Drone? _drone;

    protected override void OnLoad()
    {
        Checks.Expect("reading", "calling", "lists", "making", "hooks", "places", "running", "leaving", "second stage");
        var watch = Stopwatch.StartNew();
        GameProgram game = GameProgram.Current;
        Log.Info($"SMOKE the game was read in {watch.ElapsedMilliseconds} ms");
        Checks.True(game.FindSymbol("_ZN6TMario7performEjPN6JDrama9TGraphicsE") != 0, "TMario::perform is found");
        Checks.True(Scene.Mario is null, "no Mario before a stage");
        Checks.True(Scene.Find<TMario>("マリオ") is null, "nothing to find before a stage");
        SceneObjects.Register("Coin", static () => new LevelCoin());
        Events.Tick += _ => OnTick();

        // The stage starts with a scene, in which nothing moves: what is said there goes on with A.
        Events.PadRead += e => e.Pads[0].Buttons |= _ticks > 60 && _ticks % 40 < 5 ? PadButtons.A : 0;
    }

    private void OnTick()
    {
        if (!Player.Exists)
        {
            return;
        }

        _ticks++;
        if (Game.Area != _area)
        {
            _area = Game.Area;
            _ticks = 0;
            _stages = _area == NextArea ? 2 : 1;
        }

        if (_stages == 1)
        {
            PlayFirst();
        }
        else if (_ticks == 100)
        {
            Checks.True(Scene.Mario!.ClassName == "TMario", "Mario in the second stage");
            Checks.Equal("what is left of the circle", Scene.Actors(SceneGroup.Items).OfType<CircleCoin>().Count(), 0);
            MakeCircle();
            Checks.Done("second stage");
            GC.Collect();
        }

        if (_ticks % 100 == 0)
        {
            Log.Info($"SMOKE {Checks.Verdict}, tick {_ticks}, stage {_stages}, {LevelCoin.Performed} performs of coins, {CircleCoin.Turns} turns, {Hooks.Performs} hooked performs, {Hooks.Jumps} jumps");
        }
    }

    private void PlayFirst()
    {
        switch (_ticks)
        {
            case 2200:
                Read();
                break;
            case 2201:
                Call();
                break;
            case 2202:
                List();
                break;
            case 2203:
                Make();
                break;
            case 2204:
                Hooks.Check();
                GameCubeHooks.Start();
                break;
            case 2300:
                GameCubeHooks.Check();
                break;
            case 2400:
                Run();
                break;
            case 2420:
                Leave();
                break;
            case 2520:
                Checks.Equal("area change", Game.Warp(NextArea, 0), true);
                break;
        }
    }

    private static void Read()
    {
        TMario mario = Scene.Mario!;
        Log.Info(mario.Dump().Replace("\n", "\nSMOKE dump ", StringComparison.Ordinal));
        Checks.Equal("class name", mario.ClassName, "TMario");
        Checks.Equal("address", mario.Pointer, Player.Object.Address);
        Checks.Equal("position", mario.mPosition, Player.Position);
        Checks.Equal("health", mario.mHealth, (short)Player.Health);
        Checks.Equal("status", mario.mStatus, (uint)Player.Status);
        Checks.Near("yaw", GameAngle.ToDegrees(mario.mFaceAngle.Y), Player.Yaw, 0.1f);
        mario.mHealth = 3;
        Checks.Equal("health written", Player.Health, 3);
        mario.mHealth = 8;
        mario.mPosition += new Vector3(0, 50, 0);
        Checks.Near("position written", Player.Position.Y, mario.mPosition.Y);
        Checks.Done("reading");
    }

    private static unsafe void Call()
    {
        TMario mario = Scene.Mario!;
        Checks.True(mario.As<THitActor>() is not null, "Mario is a THitActor");
        Checks.True(mario.As<TMapObjBase>() is null, "Mario is no TMapObjBase");
        Checks.Equal("from SunNet's object", Player.Object.As<TMario>()?.Pointer ?? 0, mario.Pointer);
        Checks.Equal("back to it", mario.ToGameObject(), Player.Object);
        Checks.Equal("a second base and back", mario.AsTActor.As<TMario>()?.Pointer ?? 0, mario.Pointer);
        Checks.Equal("calcKeyCode", JDramaKey("abc"), (ushort)(((('a' * 3) + 'b') * 3) + 'c'));
        nint plane;
        float ground = Globals.gpMap.checkGround(mario.mPosition + new Vector3(0, 50, 0), &plane);
        Checks.Near("ground", ground, Stage.GroundAt(mario.mPosition + new Vector3(0, 50, 0))?.Floor ?? -1);
        Checks.True(GameClass.At<TBGCheckData>(plane)!.mNormal.Y > 0.5f, "the ground has a plane");
        Checks.Throws<InvalidOperationException>("another thread", () => Task.Run(() => mario.mHealth).GetAwaiter().GetResult());
        Checks.Done("calling");
    }

    private static ushort JDramaKey(string name) => SunNet.Engine.JDrama.TNameRef.calcKeyCode(name);

    private static void List()
    {
        foreach (SceneGroup group in Enum.GetValues<SceneGroup>())
        {
            GameItems<THitActor> actors = Scene.Actors(group);
            Log.Info($"SMOKE {group}: {actors.Count} actors, {string.Join(", ", actors.CountBy(a => a.ClassName).OrderByDescending(c => c.Value).Take(8).Select(c => $"{c.Value} {c.Key}"))}");
        }

        THitActor some = Scene.Actors(SceneGroup.Objects).First();
        Checks.True(Scene.Find<THitActor>(some.mName!) is not null, "an object by its name");
        Checks.True(Scene.Find<TMario>(some.mName!) is null, "but not as another class");
        Checks.True(Scene.Find<THitActor>("nothing of this name") is null, "no object of no name");
        Checks.True(LevelCoin.Loaded > 0, "the level's coins are the mod's");
        Checks.Equal("and all are loaded after", LevelCoin.LoadedAfter, LevelCoin.Loaded);
        Checks.True(LevelCoin.Performed > 100, "and perform");
        Log.Info($"SMOKE {LevelCoin.Loaded} coins loaded, {LevelCoin.Performed} performs");
        Checks.Done("lists");
    }

    private void Make()
    {
        Vector3 place = Player.Position + new Vector3(0, 100, 400);
        TMapObjBase coin = Globals.gpItemManager.makeObjAppear(place.X, place.Y, place.Z, 0x2000000E, false);
        Checks.True(coin.As<TCoin>() is not null, "a coin of the game");
        Checks.Equal("where it was asked for", coin.mPosition, place);
        TMapObjBase mushroom = TMapObjBaseManager.newAndRegisterObj("mushroom1up", place, Vector3.Zero, Vector3.One);
        Checks.Equal("a mushroom", mushroom.ClassName, "TMushroom1up");
        Checks.True(Vector3.Distance(coin.getFocalPoint(), coin.mPosition) < 200, "getFocalPoint is near the coin");
        _over = new TakenOver(Scene.Actors(SceneGroup.Objects).First(a => a.ClassName == "TCoinBlue").As<TCoin>()!);
        Checks.True(ReferenceEquals(GameClass.At<TCoin>(_over.Pointer), _over), "a mod's object comes back as itself");
        Checks.Equal("and is still of the game's class", _over.ClassName, "TCoinBlue");
        MakeCircle();
        _drone = new Drone(Player.Position + new Vector3(120, 30, 0));
        Scene.Add(_drone);
        _broken = new Broken();
        Scene.Add(_broken);
        _child = new BrokenChild();
        Scene.Add(_child);
        Checks.True(Scene.Actors(SceneGroup.Enemies).Contains(_child), "the actor is in its group");
        Checks.Equal("SceneObjects.Make", SceneObjects.Make("CoinRed")?.ClassName ?? "", "TCoinRed");
        Checks.True(SceneObjects.Make("Coin") is LevelCoin, "SceneObjects.Make of the mod's");
        Checks.True(SceneObjects.Make("no such class") is null, "SceneObjects.Make of nothing");
        Checks.Done("making");
    }

    private void MakeCircle()
    {
        _circle.Clear();
        for (int i = 0; i < 8; i++)
        {
            float angle = i * MathF.Tau / 8;
            var coin = new CircleCoin(angle) { mPosition = CircleCoin.PlaceFor(angle), mScaling = Vector3.One };
            coin.initAndRegister("coin");
            coin.appear();
            _circle.Add(coin);
        }
    }

    private void Run()
    {
        Checks.True(CircleCoin.Turns > 8 * 150, "the circle turns");
        Checks.True(_circle.TrueForAll(c => Vector3.Distance(c.mPosition, Player.Position) < 400), "the coins are round Mario");
        Checks.True(CircleCoin.Touched + CircleCoin.Taken == 0, "Mario is far from them");
        Checks.True(_over!.Performed > 150, "the taken over coin runs the mod's");
        Checks.True(_broken!.Calls > 100, "the broken one is still called");

        // It goes up and down, so Mario is in its reach some of the time only.
        Checks.True(_drone!.Touched > 0, "the new actor touches Mario");
        Checks.True(_drone.Shadows > 0, "and has its shadow");
        Checks.Equal("the new actor is hit", _drone.ToGameObject().Hit(HitMessage.Sprayed), true);
        Checks.Equal("and knows what by", _drone.Message, (uint)HitMessage.Sprayed);

        // Called through the game's own table, as the game does.
        TLiveActor plain = Scene.Actors(SceneGroup.Enemies).Single(a => a.Pointer == _child!.Pointer).As<TLiveActor>()!;
        Checks.Equal("an override by the game's table", CallFocalPoint(plain), new Vector3(1, 2, 3));
        Checks.Near("an override that calls its base", _child!.getGravityY(), _broken.getGravityY() + 1);
        Checks.Done("running");
    }

    private static unsafe Vector3 CallFocalPoint(TLiveActor actor)
    {
        nint* table = *(nint**)actor.Pointer;
        nint wanted = GameProgram.Current.FindSymbol("_ZNK10TLiveActor13getFocalPointEv");
        nint* known = (nint*)GameProgram.Current.FindSymbol("_ZTV10TLiveActor") + 2;
        int slot = 0;
        while (known[slot] != wanted)
        {
            slot++;
        }

        Vector3 result;
        _ = ((delegate* unmanaged<Vector3*, nint, Vector3*>)table[slot])(&result, actor.Pointer);
        return result;
    }

    private void Leave()
    {
        Checks.True(Scene.Remove(_broken!), "taken out");
        Checks.Equal("not twice", Scene.Remove(_broken!), false);
        int calls = _broken!.Calls;
        _ = Later();
        async Task Later()
        {
            await Task.Delay(500);
            Checks.Equal("no more calls", _broken.Calls, calls);
            _broken.Destroy();
            Checks.Equal("destroyed", _broken.Pointer, 0);
            Checks.Throws<InvalidOperationException>("used after", () => _broken.mPosition = default);
            Checks.Done("leaving");
            throw new InvalidOperationException("thrown on purpose in a task");
        }
    }
}
