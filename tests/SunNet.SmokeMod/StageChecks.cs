using System.Buffers.Binary;
using System.Numerics;

namespace SunNet.SmokeMod;

/// <summary>What a mod may do in a stage: Mario, the camera, objects, water, drawing.</summary>
internal sealed class StageChecks
{
    private const uint Tag = 0x5355;

    private Image? _image;
    private Texture? _texture;
    private Mesh? _mesh;
    private bool _drawn;
    private int _tick;

    public void Start()
    {
        byte[] pixels = new byte[8 * 8 * 4];
        for (int i = 0; i < 64; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(pixels.AsSpan(i * 4), new Color((byte)(i * 4), 80, 200).Rgba);
        }

        _image = Image.Create(pixels, 8, 8);
        Checks.Equal("image", (_image.Width, _image.Height), (8, 8));
        _texture = new Texture(pixels, 8, 8);
        Checks.True(_texture.Update(pixels));
        _mesh = new Mesh([
            new Corner(new Vector3(-50, 0, 0), Color.Red),
            new Corner(new Vector3(50, 0, 0), Color.Green),
            new Corner(new Vector3(0, 100, 0), Color.Blue)]);
        Events.Draw += _ => OnDraw();
    }

    public void Tick(int tick)
    {
        _tick = tick;
        if (tick > 120)
        {
            Vector3 place = Player.Position + new Vector3(0, 200, 0);
            bool mesh = _mesh!.Draw(Matrix4x4.CreateRotationY(tick * 0.05f) * Matrix4x4.CreateTranslation(place));
            bool triangles = Models.DrawTriangles(
                [
                    new TexturedCorner(place + new Vector3(0, 0, 100), new Vector2(0, 0), Color.White),
                    new TexturedCorner(place + new Vector3(0, 0, 200), new Vector2(1, 0), Color.White),
                    new TexturedCorner(place + new Vector3(0, 100, 150), new Vector2(0, 1), Color.White),
                ],
                _texture);
            if (tick == 121)
            {
                Checks.True(mesh && triangles);
                Checks.True(Models.DrawTriangles([new Corner(place, Color.Red), new Corner(place + Vector3.UnitX, Color.Red), new Corner(place + Vector3.UnitY, Color.Red)]));
            }
        }

        switch (tick)
        {
            case 120:
                LoadChecks.CheckNames();
                CheckGame();
                CheckPlayer();
                CheckStage();
                CheckEffects();
                Checks.Done("in a stage");
                break;
            case 121:
                Checks.True(HeldFludd.IsHeld);
                break;
            case 125:
                Checks.True(Player.SetStatus(MarioStatus.Jump) && Player.Status == MarioStatus.Jump && Player.StatusTicks == 0);
                Checks.True(HeldFludd.Aim() is not null);
                HeldFludd.Kick(0.5f);
                HeldFludd.Release();
                Checks.True(!HeldFludd.IsHeld);
                break;
            case 140:
                Vector3 back = Models.PlaceOf(ModelFrame.Back)?.Translation ?? default;
                Checks.Near("FLUDD on his back", Vector3.Distance(back, Player.Position), 80, 80);
                Checks.Done("later");
                break;
        }
    }

    private static void CheckGame()
    {
        Log.Info($"SMOKE game {Game.Mode}, {Game.Area}/{Game.Episode} {Stage.Name}, file {Game.SaveFile}, {Game.TicksPerSecond} ticks a second, coins {Game.Coins}, lives {Game.Lives}, shines {Game.Shines}, blue coins {Game.BlueCoins}, frame {Game.Frame}, tick {Game.Tick}");
        Checks.Equal("mode", Game.Mode, GameMode.Stage);
        Checks.True(Game.IsStageReady && !Game.IsPaused && Game.EpisodeSelect is null);
        Checks.True(Stage.Name.Length > 0);
        int coins = Game.Coins;
        Game.Coins = 42;
        Checks.Equal("coins", Game.Coins, 42);
        Game.Coins = coins;
        Game.Lives = 9;
        Checks.Equal("lives", Game.Lives, 9);
        Game.HideHud(HudParts.Lives | HudParts.Coins);
        Checks.Equal("hidden HUD", Game.HiddenHud, HudParts.Lives | HudParts.Coins);
        Game.HideHud(HudParts.None);
        Checks.Equal("Shine kept", Game.HasShine(0), Game.GetFlag(0x10000) != 0);
        Checks.True(Game.FindNative("gpMarioOriginal") == Player.Object.Address);
    }

    private static void CheckPlayer()
    {
        Log.Info($"SMOKE player {Player.Position}, health {Player.Health}/{Player.MaxHealth}, water {Player.Water}/{Player.MaxWater}, {Player.Status}, {Player.Nozzle} and {Player.SecondNozzle}, gravity {Player.Gravity}, floor {Player.FloorHeight}, water {Player.WaterHeight}");
        Checks.True(Player.Exists && Player.HasFludd);
        Vector3 before = Player.Position;
        Player.Position = before + new Vector3(0, 50, 0);
        Checks.Near("position", Player.Position.Y, before.Y + 50);
        Player.Position = before;
        Player.Velocity = new Vector3(0, 3, 0);
        Checks.Near("velocity", Player.Velocity.Y, 3);
        Player.Yaw = 90;
        Checks.Near("yaw", Player.Yaw, 90, 0.1f);
        Checks.Near("forward", Player.Forward.X, 1);
        Player.Health = 5;
        Checks.Equal("health", Player.Health, 5);
        Player.Health = Player.MaxHealth;
        Player.Water = Player.MaxWater / 2;
        Checks.Equal("water", Player.Water, Player.MaxWater / 2);
        Player.Water = Player.MaxWater;
        Player.HasSunglasses = true;
        Checks.True(Player.HasSunglasses);
        Player.HasSunglasses = false;
        Checks.True(!Player.HasSunglasses);
        Checks.True(Player.Aim(0, 10));
        Player.StopAiming();
        Checks.True(Player.SetFallStart(before.Y));
        Checks.True(Player.HideParts(PlayerParts.None));
        Checks.True(Player.Object.Position == Player.Position);
        Checks.True(Player.Object.Type.HasFlag(ActorType.Player));
        Checks.Equal("players on this screen", (SplitScreen.PlayerCount, SplitScreen.CurrentPlayer), (1, 0));
        Checks.True(SplitScreen.ViewOf(0) is null);
    }

    private static void CheckStage()
    {
        Vector3 at = Player.Position;
        Ground? ground = Stage.GroundAt(at);
        Log.Info($"SMOKE ground {ground}");
        Checks.True(ground is not null);
        Checks.Near("floor", ground?.Floor ?? 0, Player.FloorHeight, 1);
        Vector3? hit = Stage.Raycast(at + new Vector3(0, 100, 0), at - new Vector3(0, 1000, 0));
        Checks.Near("floor a ray meets", hit?.Y ?? 0, ground?.Floor ?? 0, 5);
        Checks.True(Stage.Raycast(at + new Vector3(0, 100, 0), at + new Vector3(0, 101, 0)) is null);
        Log.Info($"SMOKE walls {Stage.WallAt(at, 500)}, {Stage.KeepOutOfWalls(at, 50)}, cubes {Stage.CountCubes(CubeSet.Area)}, {Stage.IsInCube(CubeSet.Area, 0, at)}");

        StageObject[] objects = Stage.Objects(ObjectFilter.Any);
        Checks.True(objects.Length > 10);
        Checks.Equal("objects", objects.Length, Stage.CountObjects(ObjectFilter.Any));
        StageObject some = objects.First(o => o.Kind.Length > 0);
        Log.Info($"SMOKE object {some}");
        Checks.True(Stage.Objects(ObjectFilter.OfKind(some.Kind)).All(o => o.Kind == some.Kind));
        Checks.Equal("one object", Stage.Objects(ObjectFilter.OfKind(some.Kind).At(0)).Length, 1);

        GameObject[] actors = Stage.ActorsNear(at, 100000);
        Checks.True(actors.Length > 0);
        foreach (GameObject actor in actors.Take(5))
        {
            Log.Info($"SMOKE actor {actor.Name}, {actor.Kind}, {actor.Type}, {actor.States}, at {actor.Position}, health {actor.Health}/{actor.MaxHealth}, size {actor.HitSize}, water {actor.WaterMeter}, {actor.Parts().Length} parts, gravity {actor.Gravity}");
        }

        GameObject named = actors.FirstOrDefault(a => a.Name.Any(c => c > 127));
        Log.Info($"SMOKE Japanese name {named.Name}");
        if (!named.IsNone)
        {
            Checks.True(!Stage.FindObject(named.Name).IsNone);
        }

        GameObject pianta = actors.FirstOrDefault(a => a.Kind == ActorKind.Character);
        if (!pianta.IsNone)
        {
            Checks.True(pianta.SetTint(Color.Purple) && pianta.SetModelScale(1.5f));
            Checks.True(pianta.Owner == pianta);
        }

        Checks.True(Stage.FindObject("nothing has this name").IsNone);
    }

    private static void CheckEffects()
    {
        Vector3 at = Player.Position + new Vector3(0, 80, 0);
        Checks.True(Stage.Splash(at));
        Checks.True(Stage.CleanGoop(at, 100));
        Checks.True(Stage.SetViewDistance(2));
        Sound.Play(SystemSound.Coin);
        var tone = new short[4410];
        for (int i = 0; i < tone.Length; i++)
        {
            tone[i] = (short)(MathF.Sin(i * 0.1f) * 3000);
        }

        Checks.True(Sound.Play(new SoundClip(tone, 22050), 0.2f));
        Checks.True(Water.NozzleDrop() is not null);
        WaterDrop drop = Water.NozzleDrop() ?? new WaterDrop();
        drop.Position = at;
        drop.Velocity = new Vector3(0, 20, 0);
        drop.TicksLeft = 60;
        drop.Tag = Tag;
        int slot = Water.Emit(drop);
        Checks.Equal("drop", Water.Get(slot)?.Tag, Tag);
        Checks.True(Water.Count > slot);
        Checks.True(Water.Use(1) >= 0);
        Checks.True(HeldFludd.Hold(new Vector3(20, 20, 60), 1, 1000));
        Checks.True(HeldFludd.SetZoom(30) && HeldFludd.Zoom?.FieldOfView == 30);
        Checks.True(HeldFludd.SetZoom(0) && HeldFludd.Zoom is null);
    }

    private void OnDraw()
    {
        if (_tick < 122)
        {
            return;
        }

        Vector2 canvas = Draw.CanvasSize;
        Vector3 mario = Player.Position;
        Vector2? seen = Camera.ToCanvas(mario);
        if (!_drawn)
        {
            _drawn = true;
            Checks.Equal("canvas height", canvas.Y, 480);
            Checks.True(Camera.Exists && Camera.FieldOfView > 0 && Camera.Depth.Far > Camera.Depth.Near);
            var clip = Vector4.Transform(new Vector4(Vector3.Transform(mario, Camera.View), 1), Camera.Projection);
            Checks.True(seen is not null);
            Checks.Near("Mario across the canvas", ((clip.X / clip.W) + 1) / 2 * canvas.X, seen?.X ?? 0, 1);
            Checks.Near("Mario down the canvas", (1 - (clip.Y / clip.W)) / 2 * canvas.Y, seen?.Y ?? 0, 1);
            Checks.True(Draw.MeasureText("Wide", 20) > Draw.MeasureText("i", 20));
            Checks.True(Draw.Panel(Anchor.Left, 150, 60) is not null);
            Checks.Done("drawing");
        }

        if (Draw.Panel(Anchor.Left, 150, 90) is not { } panel)
        {
            return;
        }

        Draw.RectGradient(panel, Color.Blue.WithAlpha(200), Color.Black.WithAlpha(200));
        Draw.RectOutline(panel, 2, Color.White);
        Draw.Text("SunNet", new Vector2(panel.X + 8, panel.Y + 6), 18, Color.Yellow);
        Draw.Image(_image!, new Rect(panel.X + 8, panel.Y + 30, 24, 24));
        Draw.ImagePart(_image!, new Rect(0, 0, 4, 4), new Rect(panel.X + 40, panel.Y + 30, 24, 24), Color.White);
        Draw.Circle(new Vector2(panel.X + 85, panel.Y + 42), 10, Color.Green);
        Draw.CircleOutline(new Vector2(panel.X + 85, panel.Y + 42), 12, 2, Color.White);
        Draw.Triangle(new Vector2(panel.X + 105, panel.Y + 54), new Vector2(panel.X + 129, panel.Y + 54), new Vector2(panel.X + 117, panel.Y + 30), Color.Red);
        Draw.Line(new Vector2(panel.X + 8, panel.Y + 62), new Vector2(panel.X + 142, panel.Y + 62), 2, Color.Cyan);
        using (Draw.Clip(new Rect(panel.X + 8, panel.Y + 66, 60, 20)))
        {
            Draw.Rect(new Rect(panel.X, panel.Y + 60, 150, 40), Color.Orange);
        }

        Draw.WorldRing(mario, 100, 2, Color.Cyan);
        Draw.WorldBox(mario + new Vector3(0, 80, 0), new Vector3(60, 80, 60), 1, Color.White);
        Draw.WorldLine(mario, mario + (Player.Forward * 300), 2, Color.Red);
        _ = Draw.WorldText("Mario", mario + new Vector3(0, 180, 0), 20, Color.White, scaled: false);
    }
}
