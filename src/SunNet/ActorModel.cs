using System.Globalization;
using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The model of an actor, by its parts: its joints are where its limbs turn, its materials are what its parts are drawn with. Good until the stage changes. Mod API 1.9: on an older game each member throws <see cref="NotSupportedException"/>.</summary>
/// <remarks>What a model cannot do is not done: a method says so by returning false or 0.</remarks>
/// <param name="Address">The address of its actor, 0 for none.</param>
public readonly unsafe record struct ActorModel(nint Address)
{
    /// <summary>How many places a character has for what it wears.</summary>
    public const int WornPlaces = 12;

    /// <summary>There is no model.</summary>
    public bool IsNone => Address == 0;

    /// <summary>The names of its joints: "kubi" is a Pianta's head.</summary>
    public string[] Joints
    {
        get
        {
            Need(Table->Parts);
            var names = new string[Math.Max(Table->Parts->JointCount(Address), 0)];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = GameText.Read(Table->Parts->JointName(Address, i));
            }

            return names;
        }
    }

    /// <summary>The names of its materials: "fuku" is in those of a Pianta's clothes.</summary>
    public string[] Materials
    {
        get
        {
            Need(Table->Parts);
            var names = new string[Math.Max(Table->Parts->MaterialCount(Address), 0)];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = GameText.Read(Table->Parts->MaterialName(Address, i));
            }

            return names;
        }
    }

    /// <summary>How many corners it has.</summary>
    public int VertexCount
    {
        get
        {
            Need(Table->Parts);
            return Table->Parts->VertexCount(Address);
        }
    }

    /// <summary>Where a joint was last drawn in the world, to put a <see cref="Mesh"/> on it. Null when it has no such joint.</summary>
    /// <param name="name">Its name, or null for the first.</param>
    public Matrix4x4? PlaceOf(string? name = null)
    {
        Need(Table->Parts);
        float* rows = stackalloc float[NativeMatrix.Size];
        fixed (byte* text = GameText.Bytes(name ?? ""))
        {
            return Table->Parts->Joint(Address, text, rows) != 0 ? NativeMatrix.Read(rows) : null;
        }
    }

    /// <summary>Draws parts of this one in a colour, their shading kept.</summary>
    /// <param name="material">What is in the names of their materials, or null for every part.</param>
    /// <param name="color">The colour; its alpha says how far towards it, 0 for not at all.</param>
    /// <returns>How many parts.</returns>
    public int SetTint(string? material, Color color)
    {
        Need(Table->Parts);
        fixed (byte* text = GameText.Bytes(material ?? ""))
        {
            return Table->Parts->Tint(Address, text, color.Rgba);
        }
    }

    /// <summary>Leaves parts out of the picture, for every actor that shares the model.</summary>
    /// <param name="material">What is in the names of their materials, or null for every part.</param>
    /// <param name="hidden">Whether to leave them out, or to show them again.</param>
    /// <returns>How many parts.</returns>
    public int Hide(string? material, bool hidden = true)
    {
        Need(Table->Parts);
        fixed (byte* text = GameText.Bytes(material ?? ""))
        {
            return Table->Parts->Hide(Address, text, hidden ? 1 : 0);
        }
    }

    /// <summary>Shrinks a joint of this one to nothing, with those it carries.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="hidden">Whether to, or to show it again.</param>
    public bool HideJoint(string name, bool hidden = true)
    {
        ArgumentNullException.ThrowIfNull(name);
        Need(Table->Parts);
        fixed (byte* text = GameText.Bytes(name))
        {
            return Table->Parts->HideJoint(Address, text, hidden ? 1 : 0) != 0;
        }
    }

    /// <summary>What a character wears in a place: a hat, glasses, a moustache. Null for nothing.</summary>
    /// <param name="place">The place, from 0 up to <see cref="WornPlaces"/>.</param>
    public string? WornAt(int place)
    {
        Need(Table->Parts);
        byte* name = Table->Parts->WornName(Address, place);
        return name is null ? null : GameText.Read(name);
    }

    /// <summary>Takes off what this character wears in a place.</summary>
    /// <param name="place">The place, from 0 up to <see cref="WornPlaces"/>.</param>
    /// <param name="hidden">Whether to take it off, or to put it back.</param>
    public bool HideWorn(int place, bool hidden = true)
    {
        Need(Table->Parts);
        return Table->Parts->HideWorn(Address, place, hidden ? 1 : 0) != 0;
    }

    /// <summary>Holds its animations still. It may still move across the stage.</summary>
    /// <param name="frozen">Whether to hold them, or to let them go.</param>
    public bool Freeze(bool frozen = true)
    {
        Need(Table->Parts);
        return Table->Parts->FreezeAnim(Address, frozen ? 1 : 0) != 0;
    }

    /// <summary>Where a corner is in the model, or null when there is none.</summary>
    /// <param name="index">The corner, from 0.</param>
    public Vector3? VertexAt(int index)
    {
        Need(Table->Parts);
        Vector3 place;
        return Table->Parts->Vertex(Address, index, (float*)&place) != 0 ? place : null;
    }

    /// <summary>Moves a corner, for every actor that shares the model. Put it back when you are done.</summary>
    /// <param name="index">The corner, from 0.</param>
    /// <param name="place">Where, in the model.</param>
    public bool SetVertex(int index, Vector3 place)
    {
        Need(Table->Parts);
        return Table->Parts->SetVertex(Address, index, (float*)&place) != 0;
    }

    /// <summary>The address of its actor: the rest may be asked only while the stage lasts.</summary>
    public override string ToString() => IsNone ? "no model" : string.Create(CultureInfo.InvariantCulture, $"model of 0x{Address:X}");
}
