namespace SunNet.Engine;

/// <summary>From the objects of SunNet to the game's own, and back.</summary>
public static class GameObjectExtensions
{
    /// <summary>The object as one of the game's classes, or null when it is none.</summary>
    /// <typeparam name="T">The class: <see cref="TLiveActor"/> for anything that moves.</typeparam>
    /// <param name="of">The object.</param>
    public static T? As<T>(this GameObject of)
        where T : GameClass, IGameClass<T> => GameClass.At<THitActor>(of.Address)?.As<T>();

    /// <summary>The object for the rest of SunNet, that works with any build of the game.</summary>
    /// <param name="of">The object.</param>
    public static GameObject ToGameObject(this THitActor of)
    {
        ArgumentNullException.ThrowIfNull(of);
        return new GameObject(of.Pointer);
    }
}
