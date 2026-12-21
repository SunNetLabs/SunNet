using System.ComponentModel;

namespace SunNet.Engine;

/// <summary>What the library knows of a class of the game. The generated classes have it.</summary>
/// <typeparam name="T">The class.</typeparam>
public interface IGameClass<T>
    where T : GameClass, IGameClass<T>
{
    /// <summary>Its layout in this game.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    static abstract ClassLayout LayoutOf { get; }

    /// <summary>Uses an object that is in the game already.</summary>
    /// <param name="at">Where it is.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    static abstract T From(GamePointer at);
}
