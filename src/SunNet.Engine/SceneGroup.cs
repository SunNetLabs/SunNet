namespace SunNet.Engine;

/// <summary>The groups the actors of a stage are in. The game looks for what touches what group by group.</summary>
public enum SceneGroup
{
    /// <summary>The objects: blocks, fruits, switches. They are touched, and are not told what they touch.</summary>
    Objects,

    /// <summary>The enemies. They touch and are touched: what they touch is in their <c>mCollisions</c>.</summary>
    Enemies,

    /// <summary>What Mario takes: coins, Shines. They are told of Mario only.</summary>
    Items,

    /// <summary>The map and what moves with it. It touches nothing by this way.</summary>
    Map,

    /// <summary>The people of the island. They touch and are touched.</summary>
    Npcs,

    /// <summary>The bosses. They touch and are touched.</summary>
    Bosses,
}
