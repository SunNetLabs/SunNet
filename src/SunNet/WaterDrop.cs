using System.Numerics;
using System.Runtime.InteropServices;

namespace SunNet;

/// <summary>A drop of FLUDD's water.</summary>
[StructLayout(LayoutKind.Sequential)]
public unsafe struct WaterDrop
{
    private uint _size;
    private Vector3 _position;
    private Vector3 _velocity;
    private float _dropSize;
    private float _hitRadius;
    private float _hitHeight;
    private int _alive;
    private int _attack;
    private uint _tag;
    private int _flags;
    private int _player;
    private float _rate;
    private int _landed;
    private float _clean;
    private int _unseen;

    /// <summary>An empty drop, ready to be filled.</summary>
    public WaterDrop() => _size = (uint)sizeof(WaterDrop);

    /// <summary>Where it is.</summary>
    public Vector3 Position { readonly get => _position; set => _position = value; }

    /// <summary>How it moves, in units a tick.</summary>
    public Vector3 Velocity { readonly get => _velocity; set => _velocity = value; }

    /// <summary>How big it is, drawn and in the goop it cleans.</summary>
    public float DropSize { readonly get => _dropSize; set => _dropSize = value; }

    /// <summary>How far round it it reaches what it hits.</summary>
    public float HitRadius { readonly get => _hitRadius; set => _hitRadius = value; }

    /// <summary>How far up and down it reaches what it hits.</summary>
    public float HitHeight { readonly get => _hitHeight; set => _hitHeight = value; }

    /// <summary>The ticks it has left.</summary>
    public int TicksLeft { readonly get => _alive; set => _alive = value; }

    /// <summary>How hard it hits: 1 to 255.</summary>
    public int Attack { readonly get => _attack; set => _attack = value; }

    /// <summary>The number a mod gives it to know it again. 0 for the game's own.</summary>
    public uint Tag { readonly get => _tag; set => _tag = value; }

    /// <summary>The game's flags for the drops it makes, 0 for those of its stream.</summary>
    public int Flags { readonly get => _flags; set => _flags = value; }

    /// <summary>The player whose FLUDD made it, -1 for none.</summary>
    public int Player { readonly get => _player; set => _player = value; }

    /// <summary>The water of the tank one drop of the stream uses.</summary>
    public readonly float Rate => _rate;

    /// <summary>0 while it flies, 1 on the ground, 2 on a wall.</summary>
    public readonly int Landed => _landed;

    /// <summary>How far round it it washes goop off as it lands.</summary>
    public readonly float CleanRadius => _clean;

    /// <summary>Left out of the water's drawing, for a mod that draws it itself.</summary>
    public bool Unseen { readonly get => _unseen != 0; set => _unseen = value ? 1 : 0; }
}
