using System.Globalization;
using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>An object of the game: Mario, an enemy, an item, a part of the stage. Good until the stage changes: do not keep it past that.</summary>
/// <remarks>What an object cannot do is not done: a method says so by returning false.</remarks>
/// <param name="Address">Where it is in the game's memory, 0 for none.</param>
public readonly unsafe record struct GameObject(nint Address)
{
    private const int MostParts = 32;

    /// <summary>There is no object.</summary>
    public bool IsNone => Address == 0;

    /// <summary>The name the stage gives it, often in Japanese.</summary>
    public string Name => GameText.Read(Table->Game->ObjectName(Address));

    /// <summary>What it is: a number whose high bits are <see cref="ActorType"/>'s. 0 when it is no actor.</summary>
    public ActorType Type => (ActorType)Table->Game->ObjectType(Address);

    /// <summary>What it is, among what the game's mod API knows by name.</summary>
    public ActorKind Kind => (ActorKind)Table->Actor->Kind(Address);

    /// <summary>Its model, to change it part by part.</summary>
    public ActorModel Model => new(Address);

    /// <summary>What state it is in.</summary>
    public ActorStates States => (ActorStates)Table->Actor->Flags(Address);

    /// <summary>Where it is. Zero for an object without a place.</summary>
    public Vector3 Position
    {
        get
        {
            Vector3 position = default;
            _ = Table->Game->ObjectPosition(Address, &position);
            return position;
        }
    }

    /// <summary>How it moves, in units a tick.</summary>
    public Vector3 Velocity
    {
        get
        {
            Vector3 velocity = default;
            _ = Table->Actor->Velocity(Address, &velocity);
            return velocity;
        }
    }

    /// <summary>How much faster it falls each tick.</summary>
    public float Gravity => Table->Actor->Gravity(Address);

    /// <summary>The health of an enemy, -1 for what has none.</summary>
    public int Health => Table->Game->ObjectHealth(Address, null);

    /// <summary>The most health the enemy can have, -1 for what has none.</summary>
    public int MaxHealth
    {
        get
        {
            int max = -1;
            return Table->Game->ObjectHealth(Address, &max) < 0 ? -1 : max;
        }
    }

    /// <summary>The boss or actor a hit part belongs to, or the object itself.</summary>
    public GameObject Owner => new(Table->Actor->Owner(Address));

    /// <summary>How far round it and how high it is hit.</summary>
    public (float Radius, float Height) HitSize
    {
        get
        {
            float radius = 0, height = 0;
            _ = Table->Actor->HitSize(Address, &radius, &height);
            return (radius, height);
        }
    }

    /// <summary>The water a boss, a character or a hiding picture still takes before it is beaten, or null.</summary>
    public WaterMeter? WaterMeter
    {
        get
        {
            var meter = new SmsWaterMeter { Size = (uint)sizeof(SmsWaterMeter) };
            return Table->Actor->WaterMeter(Address, &meter) == 0 ? null
                : new WaterMeter(meter.Left, meter.Most, meter.Open != 0, meter.Wait, meter.Spot, meter.SpotRadius);
        }
    }

    /// <summary>The parts of a boss that can be hit: teeth, a head, a mouth.</summary>
    public GameObject[] Parts()
    {
        nint* found = stackalloc nint[MostParts];
        return ToArray(found, Math.Min(Table->Actor->Parts(Address, found, MostParts), MostParts));
    }

    /// <summary>Puts it somewhere.</summary>
    /// <param name="position">Where.</param>
    public bool SetPosition(Vector3 position) => Table->Game->ObjectSetPosition(Address, &position) != 0;

    /// <summary>Puts an enemy or a character somewhere, as one carried along a path.</summary>
    /// <param name="position">Where.</param>
    public bool Carry(Vector3 position) => Table->Actor->SetPosition(Address, &position) != 0;

    /// <summary>Changes how it moves.</summary>
    /// <param name="velocity">Its speed, in units a tick.</param>
    public bool SetVelocity(Vector3 velocity) => Table->Actor->SetVelocity(Address, &velocity) != 0;

    /// <summary>Turns it to face a way.</summary>
    /// <param name="degrees">0 faces +Z, 90 faces +X.</param>
    public bool SetYaw(float degrees) => Table->Actor->SetYaw(Address, degrees) != 0;

    /// <summary>Moves it across the ground, kept out of the walls and in the stage.</summary>
    /// <param name="x">How far along X.</param>
    /// <param name="z">How far along Z.</param>
    public bool Push(float x, float z) => Table->Actor->Push(Address, x, z) != 0;

    /// <summary>Throws a ball or a fruit as a blast would.</summary>
    /// <param name="push">Which way and how hard, in units a tick.</param>
    public bool Knock(Vector3 push) => Table->Actor->Knock(Address, &push) != 0;

    /// <summary>Says whether it is off the ground. Thrown up, its own fall brings it down.</summary>
    /// <param name="airborne">Whether it is.</param>
    public bool SetAirborne(bool airborne) =>
        Table->Actor->SetFlags(Address, airborne ? (uint)ActorStates.Airborne : 0, airborne ? 0 : (uint)ActorStates.Airborne) != 0;

    /// <summary>Defeats a small enemy as a stomp does, coins and all.</summary>
    public bool Defeat() => Table->Actor->Defeat(Address) != 0;

    /// <summary>Defeats an enemy that breaks when it is thrown against a wall.</summary>
    public bool DefeatAgainstWall() => Table->Actor->WallDefeat(Address) != 0;

    /// <summary>Hits it as the game's own hits do.</summary>
    /// <param name="message">The hit.</param>
    /// <param name="sender">What hits it: Mario when there is none.</param>
    /// <returns>Whether it took the hit.</returns>
    public bool Hit(HitMessage message, GameObject sender = default) => Table->Actor->Send(Address, sender.Address, (uint)message) != 0;

    /// <summary>Changes the water it still takes before it is beaten.</summary>
    /// <param name="left">How much: 0 beats it.</param>
    /// <param name="effects">With the game's sounds and sparkles.</param>
    public bool SetWaterMeter(int left, bool effects = true) => Table->Actor->SetWaterMeter(Address, left, effects ? 1 : 0) != 0;

    /// <summary>Changes how long it waits before it takes water again.</summary>
    /// <param name="ticks">The ticks.</param>
    public bool SetWaterWait(int ticks) => Table->Actor->SetWaterWait(Address, ticks) != 0;

    /// <summary>Draws its model bigger or smaller, about its middle.</summary>
    /// <param name="scale">1 for its own size.</param>
    public bool SetModelScale(float scale) => Table->Actor->SetModelScale(Address, scale) != 0;

    /// <summary>Draws this object alone in a colour, its shading kept, until the stage changes.</summary>
    /// <param name="color">The colour; its alpha says how far towards it, 0 for not at all.</param>
    public bool SetTint(Color color) => Table->Game->ObjectSetTint(Address, color.Rgba) != 0;

    /// <summary>Changes a colour of its model, and of every object that shares it.</summary>
    /// <param name="which">Which colour.</param>
    /// <param name="color">The colour.</param>
    public bool SetModelColor(ModelColor which, Color color) => Table->Game->ObjectSetColor(Address, (int)which, color.Rgba) != 0;

    /// <summary>Puts flames, sparks or smoke on it for this tick: ask each tick it lasts.</summary>
    /// <param name="effect">Which.</param>
    public bool ShowEffect(ActorEffect effect) => Table->Actor->Effect(Address, (int)effect) != 0;

    /// <summary>Puts a particle effect of the game on it, following it. A lasting one goes on while it is asked for each tick.</summary>
    /// <param name="id">The game's number for the effect.</param>
    /// <param name="joint">The joint of its model it is on, -1 for its position.</param>
    public bool PlayParticle(uint id, int joint = -1) => Table->Game->ObjectParticle(Address, id, joint) != 0;

    /// <summary>Its address: the rest may be asked only while the stage lasts.</summary>
    public override string ToString() => IsNone ? "no object" : string.Create(CultureInfo.InvariantCulture, $"object 0x{Address:X}");

    internal static GameObject[] ToArray(nint* found, int count)
    {
        var objects = new GameObject[Math.Max(count, 0)];
        for (int i = 0; i < objects.Length; i++)
        {
            objects[i] = new GameObject(found[i]);
        }

        return objects;
    }
}
