using System.Numerics;

namespace SunNet.SmokeMod;

/// <summary>What came with mod API 1.9: there on a newer game, and told to be missing on an older one.</summary>
internal sealed class NewerChecks
{
    private const float Half = 3000;

    private SolidBody? _lift;
    private float _height;
    private bool _stood;

    public static bool IsNewer => Game.ApiVersion >= new Version(1, 9);

    public void Start()
    {
        Checks.Expect("newer");
        if (!IsNewer)
        {
            Checks.Throws<NotSupportedException>("solid bodies on an older game", () => _ = new SolidBody([Vector3.Zero, Vector3.UnitZ, Vector3.UnitX]));
            Checks.Throws<NotSupportedException>("levels on an older game", () => _ = Levels.All);
            Checks.Throws<NotSupportedException>("models on an older game", () => _ = Player.Model);
            Checks.Throws<NotSupportedException>("another mod on an older game", () => Mod.SetLoaded("nobody", true));
            Checks.Throws<NotSupportedException>("FLUDD on an older game", () => Game.FluddSays("no"));
            Checks.Throws<NotSupportedException>("a slide on an older game", () => Player.SetGroundTilt(true));
            Checks.Throws<NotSupportedException>("the disc on an older game", () => _ = Image.FromDisc("data/game_6.szs"));
            Checks.Throws<NotSupportedException>("music on an older game", Sound.StopMusic);
            Checks.Done("newer");
            return;
        }

        Checks.True(!Mod.SetLoaded("nobody", true) && !Mod.SetLoaded(Mod.Id, false));
        Image picture = Image.FromDisc("data/game_6.szs", "timg/coin_number_0.bti");
        Log.Info($"SMOKE picture of the disc {picture.Width} by {picture.Height}");
        Checks.True(picture.Width > 0 && picture.Height > 0);
        Checks.Throws<FileNotFoundException>("no picture of the disc", () => _ = Image.FromDisc("data/nothing.bti"));
        Checks.True(!Levels.GoesOn);
        Levels.GoesOn = true;
        Checks.True(Levels.GoesOn);
        Levels.GoesOn = false;
        CustomLevel[] levels = Levels.All;
        Log.Info($"SMOKE levels: {string.Join("; ", levels.AsEnumerable())}");
        Checks.True(levels.All(l => l.Id.Length > 0 && l.Name.Length > 0 && Directory.Exists(l.Folder)));
        Checks.True(!Levels.Enter("nothing") && Levels.ShinesFound >= 0);
    }

    public void Tick(int tick)
    {
        if (!IsNewer)
        {
            return;
        }

        switch (tick)
        {
            case 200:
                CheckModels();
                CheckOthers();
                break;
            case 260:
                _height = Player.Position.Y + 600;
                _lift = new SolidBody(
                [
                    new Vector3(-Half, 0, -Half), new Vector3(-Half, 0, Half), new Vector3(Half, 0, -Half),
                    new Vector3(Half, 0, -Half), new Vector3(-Half, 0, Half), new Vector3(Half, 0, Half),
                ]);
                Checks.True(!_lift.IsStoodOn());
                Checks.True(_lift.Place(Matrix4x4.CreateTranslation(Player.Position with { Y = _height })));
                Player.Position = Player.Position with { Y = _height + 100 };
                break;
            case > 260 and < 340:
                _stood |= _lift!.IsStoodOn() && MathF.Abs(Player.Position.Y - _height) < 1;
                break;
            case 340:
                Checks.True(_stood);
                Checks.True(_lift!.Hide());
                _lift.Dispose();
                Checks.True(_lift.IsGone && !_lift.Hide());
                Sound.StopMusic();
                Checks.Done("newer");
                break;
        }
    }

    private static void CheckModels()
    {
        ActorModel mario = Player.Model;
        Checks.True(!mario.IsNone && mario.Joints.Length > 10 && mario.Materials.Length > 0 && mario.VertexCount > 100);
        Checks.True(!Player.FluddModel.IsNone && Player.YoshiModel.IsNone);
        Checks.Near("Mario's first joint", Vector3.Distance(mario.PlaceOf()?.Translation ?? default, Player.Position), 0, 200);
        Checks.True(mario.PlaceOf("no such joint") is null);
        Checks.Equal("tinted parts", mario.SetTint(null, Color.Red) > 0, true);
        Checks.True(mario.SetTint(null, Color.Red.WithAlpha(0)) > 0);
        Vector3? corner = mario.VertexAt(0);
        Checks.True(corner is not null && mario.SetVertex(0, corner.Value + Vector3.UnitY));
        Checks.Near("corner moved", mario.VertexAt(0)?.Y ?? 0, (corner?.Y ?? 0) + 1);
        Checks.True(mario.SetVertex(0, corner ?? default) && mario.VertexAt(mario.VertexCount) is null);

        GameObject person = Stage.ActorsNear(Player.Position, 100000).FirstOrDefault(a => a.Kind == ActorKind.Character);
        if (person.IsNone)
        {
            return;
        }

        ActorModel model = person.Model;
        string?[] worn = [.. Enumerable.Range(0, ActorModel.WornPlaces).Select(model.WornAt)];
        Log.Info($"SMOKE character {person.Name}: joints {string.Join(' ', model.Joints)}; materials {string.Join(' ', model.Materials)}; wears {string.Join(' ', worn.Where(w => w is not null))}");
        Checks.True(model.HideJoint(model.Joints[^1]) && model.HideJoint(model.Joints[^1], false));
        Checks.True(model.Hide(model.Materials[0]) > 0 && model.Hide(model.Materials[0], false) > 0);
        Checks.True(model.Freeze() && model.Freeze(false));
        int place = Array.FindIndex(worn, w => w is not null);
        Checks.Equal("something worn taken off", place < 0 || (model.HideWorn(place) && model.HideWorn(place, false)), true);
    }

    private static void CheckOthers()
    {
        Checks.True(Player.SetGroundTilt(true) && Player.SetGroundTilt(false));
        Checks.True(Player.SetSlideVelocity(new Vector3(1, 0, 0)));
        Log.Info($"SMOKE Yoshi's colour {Player.SetYoshiColor(Color.Purple)}, {Player.SetYoshiColor(null)}");
        Checks.True(Game.FluddSays("Hello from C#.\nSunNet speaks!", TimeSpan.FromSeconds(3)));
        byte[] pixels = new byte[16 * 16 * 4];
        pixels.AsSpan().Fill(255);
        Checks.True(Game.SetHudPicture("c_ic", pixels, 16, 16));

        var tone = new short[22050 * 2];
        for (int i = 0; i < tone.Length; i++)
        {
            tone[i] = (short)(MathF.Sin(i / 2 * 0.1f) * 2000);
        }

        Checks.True(Sound.PlayMusic(new MusicClip(tone, 22050), 0.2f));
        Checks.True(Levels.Current is null);
    }
}
