namespace SunNet.Engine;

/// <summary>Has the game call a method of the mod in place of one of its functions.</summary>
/// <remarks>
/// <para>The method takes what the function takes. Before it comes the game's own function, as a delegate, and the object it is called on:</para>
/// <code>
/// [Hook(typeof(TMario), nameof(TMario.decHP))]
/// private void OnHurt(Action&lt;TMario, int&gt; original, TMario mario, int amount) => original(mario, amount * 2);
/// </code>
/// <para>It is a method of the mod's class, or a static one of any class. The hooks are in place before <see cref="Mod.OnLoad"/>, and go with the mod.</para>
/// <para>When the method throws, the log says so once, and the game gets what its own function gives.</para>
/// </remarks>
/// <param name="type">The game's class that has the function, or <c>Functions</c> for one outside of classes.</param>
/// <param name="function">The function's name, ".ctor" for the class's constructors.</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class HookAttribute(Type type, string function) : Attribute
{
    /// <summary>The game's class.</summary>
    public Type Type { get; } = type;

    /// <summary>The function's name.</summary>
    public string Function { get; } = function;
}
