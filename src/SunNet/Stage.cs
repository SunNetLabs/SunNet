using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The stage being played: its map, its objects and its effects.</summary>
public static unsafe class Stage
{
    /// <summary>The name of the stage.</summary>
    public static string Name => NameOf(Game.Area);

    /// <summary>The name of a stage: "DELFINO PLAZA". Empty when it has none, and while the game starts: not in OnLoad.</summary>
    /// <param name="area">The stage.</param>
    public static string NameOf(Area area) => NativeText.ReadFromFile(Table->Game->AreaName((int)area)) ?? "";

    /// <summary>The object of a name, or none (<see cref="GameObject.IsNone"/>).</summary>
    /// <param name="name">The name the stage gives it, often in Japanese.</param>
    public static GameObject FindObject(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        fixed (byte* text = GameText.Bytes(name))
        {
            return new GameObject(Table->Game->FindObject(text));
        }
    }

    /// <summary>How many objects of the stage a filter picks, whatever its index.</summary>
    /// <param name="filter">The filter.</param>
    public static int CountObjects(ObjectFilter filter)
    {
        fixed (byte* kind = NativeText.Bytes(filter.Kind ?? ""))
        {
            return Table->Game->ObjectCount(filter.FirstType, filter.LastType, kind);
        }
    }

    /// <summary>The objects of the stage a filter picks.</summary>
    /// <param name="filter">The filter.</param>
    public static StageObject[] Objects(ObjectFilter filter)
    {
        int first = Math.Max(filter.Index, 0);
        int end = filter.Index < 0 ? CountObjects(filter) : first + 1;
        var objects = new List<StageObject>(Math.Max(end - first, 0));
        fixed (byte* kind = NativeText.Bytes(filter.Kind ?? ""))
        {
            for (int i = first; i < end; i++)
            {
                var info = new SmsObjectInfo { Size = (uint)sizeof(SmsObjectInfo) };
                if (Table->Game->ObjectInfo(filter.FirstType, filter.LastType, kind, i, &info) != 0)
                {
                    objects.Add(new StageObject(
                        info.Type, NativeText.Read(info.Kind, 32), info.Position, info.Rotation, info.Scale, info.Alive != 0, info.Hidden != 0, info.Spawned));
                }
            }
        }

        return [.. objects];
    }

    /// <summary>The enemies, characters and items near a place, but the dead and the hidden.</summary>
    /// <param name="position">The place.</param>
    /// <param name="radius">How far round, above and below it.</param>
    /// <param name="states">Only those in one of these states, any when there is none.</param>
    public static GameObject[] ActorsNear(Vector3 position, float radius, ActorStates states = ActorStates.None)
    {
        int count = Table->Actor->Near(&position, radius, (uint)states, null, 0);
        if (count <= 0)
        {
            return [];
        }

        var found = new nint[count];
        fixed (nint* to = found)
        {
            return GameObject.ToArray(to, Math.Min(Table->Actor->Near(&position, radius, (uint)states, to, count), count));
        }
    }

    /// <summary>The ground at a place, or null off the stage's map.</summary>
    /// <param name="position">The place.</param>
    public static Ground? GroundAt(Vector3 position)
    {
        var ground = new SmsGround { Size = (uint)sizeof(SmsGround) };
        return Table->Game->Ground(&position, &ground) == 0 ? null
            : new Ground(ground.Floor, ground.FloorType, ground.Water != 0, ground.HasWater != 0 ? ground.WaterY : null, ground.Roof);
    }

    /// <summary>Where a line first meets the stage's map, or null when nothing is in the way.</summary>
    /// <param name="from">Its start.</param>
    /// <param name="to">Its end.</param>
    public static Vector3? Raycast(Vector3 from, Vector3 to)
    {
        Vector3 hit;
        return Table->Game->Ray(&from, &to, &hit) != 0 ? hit : null;
    }

    /// <summary>The way out of a wall near a place, or null when there is none.</summary>
    /// <param name="position">The place.</param>
    /// <param name="radius">How far round it.</param>
    public static Vector3? WallAt(Vector3 position, float radius)
    {
        Vector3 normal;
        return Table->Game->WallAt(&position, radius, &normal) != 0 ? normal : null;
    }

    /// <summary>Keeps a body out of the walls round it, as the game keeps Mario.</summary>
    /// <param name="position">Where it is.</param>
    /// <param name="radius">How wide it is.</param>
    /// <returns>Where it is put, and the way out of the wall that moved it, if one did.</returns>
    public static (Vector3 Position, Vector3? Wall) KeepOutOfWalls(Vector3 position, float radius)
    {
        Vector3 put = position, normal;
        return Table->Game->OutOfWalls(&position, radius, &put, &normal) != 0 ? (put, normal) : (position, null);
    }

    /// <summary>How many trigger volumes of a set the stage has.</summary>
    /// <param name="set">The set.</param>
    public static int CountCubes(CubeSet set) => Table->Game->CubeCount((int)set);

    /// <summary>Whether a place is in a trigger volume.</summary>
    /// <param name="set">Its set.</param>
    /// <param name="index">Which of the set, from 0.</param>
    /// <param name="position">The place.</param>
    public static bool IsInCube(CubeSet set, int index, Vector3 position) => Table->Game->InCube((int)set, index, &position) > 0;

    /// <summary>Splashes water.</summary>
    /// <param name="position">Where.</param>
    /// <param name="size">How big: about 10 for a drop, 30 for a dive.</param>
    public static bool Splash(Vector3 position, float size = 30) => Table->Game->Splash(&position, size) != 0;

    /// <summary>Washes the goop off the ground and the walls.</summary>
    /// <param name="position">Where.</param>
    /// <param name="radius">How far round it.</param>
    public static bool CleanGoop(Vector3 position, float radius) => Table->Game->CleanGoop(&position, radius) != 0;

    /// <summary>Plays a particle effect of the game once. A lasting one, 253 to 466 or 486 to 504, is for <see cref="GameObject.PlayParticle"/>.</summary>
    /// <param name="id">The game's number for the effect.</param>
    /// <param name="position">Where.</param>
    public static bool PlayParticle(uint id, Vector3 position) => Table->Game->Particle(id, &position) != 0;

    /// <summary>Has the enemies and the characters seen and moving from further.</summary>
    /// <param name="scale">How many times the game's own distances: 1 for the game's own.</param>
    public static bool SetViewDistance(float scale)
    {
        Undo.Note(nameof(SetViewDistance), static () => SetViewDistance(1));
        return Table->Game->SetViewDistance(scale) != 0;
    }
}
