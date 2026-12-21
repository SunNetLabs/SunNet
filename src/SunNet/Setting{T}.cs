using SunNet.Hosting;

namespace SunNet;

/// <summary>A setting of the mod, in the game's Mods menu.</summary>
/// <typeparam name="T">What it holds.</typeparam>
public sealed class Setting<T> : MenuOption
{
    private readonly Func<T> _read;
    private readonly Action<T> _write;

    internal Setting(string key, Func<T> read, Action<T> write)
        : base(key)
    {
        _read = read;
        _write = write;
    }

    /// <summary>The player changed it in the menu.</summary>
    public event Action<T>? Changed;

    /// <summary>Its value now.</summary>
    public T Value
    {
        get => _read();
        set => _write(value);
    }

    /// <summary>Its value now.</summary>
    /// <param name="setting">The setting.</param>
    public static implicit operator T(Setting<T> setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return setting.Value;
    }

    /// <summary>Its value as text.</summary>
    public override string ToString() => $"{Value}";

    internal Setting<T> Show(string label, OptionType type, float value, float min, float max, float step, string[]? choices = null)
    {
        AddToMenu(label, type, value, min, max, step, choices ?? []);
        return this;
    }

    private protected override void OnChanged() => Changed?.Invoke(Value);
}
