using System.Numerics;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The drops of water flying in the stage.</summary>
/// <remarks>The slot of a drop changes as the drops before it end: know a drop again by its <see cref="WaterDrop.Tag"/>.</remarks>
public static unsafe class Water
{
    /// <summary>How many there are, in slots from 0.</summary>
    public static int Count => Table->Water->Count();

    /// <summary>The drop FLUDD would make now with the nozzle it has out, or null without FLUDD.</summary>
    /// <param name="player">Whose FLUDD, in split screen: 0 or 1.</param>
    public static WaterDrop? NozzleDrop(int player = 0)
    {
        var drop = new WaterDrop();
        return Table->Water->NozzleDrop(player, &drop) != 0 ? drop : null;
    }

    /// <summary>Makes a drop.</summary>
    /// <param name="drop">The drop.</param>
    /// <returns>Its slot, or -1 when there is no room.</returns>
    public static int Emit(WaterDrop drop) => Table->Water->Emit(&drop);

    /// <summary>The drop of a slot, or null.</summary>
    /// <param name="slot">The slot.</param>
    public static WaterDrop? Get(int slot)
    {
        var drop = new WaterDrop();
        return Table->Water->Get(slot, &drop) != 0 ? drop : null;
    }

    /// <summary>Changes the place, speed, life, tag and size of a drop.</summary>
    /// <param name="slot">Its slot.</param>
    /// <param name="drop">What it is now.</param>
    public static bool Set(int slot, WaterDrop drop) => Table->Water->Set(slot, &drop) != 0;

    /// <summary>The slot of the drop that hit something, or -1.</summary>
    /// <param name="sender">The sender of the hit.</param>
    public static int SlotOf(GameObject sender) => Table->Water->DropOf(sender.Address);

    /// <summary>Uses FLUDD's water as its stream does.</summary>
    /// <param name="drops">For how many drops.</param>
    /// <param name="player">Whose FLUDD, in split screen: 0 or 1.</param>
    /// <returns>The water left, -1 without FLUDD.</returns>
    public static int Use(int drops, int player = 0) => Table->Water->Use(player, drops);

    /// <summary>Where a place is seen in a half of the split screen: water leaves the FLUDD in front of a first-person player, and the other sees it leave the one on their back.</summary>
    /// <param name="position">The place.</param>
    /// <param name="view">The half: 0 or 1.</param>
    public static Vector3 SeenFrom(Vector3 position, int view)
    {
        _ = Table->Water->SeenAt(&position, view);
        return position;
    }
}
