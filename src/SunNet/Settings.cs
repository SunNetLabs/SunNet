using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The mod's settings, kept from a game to the next. Those made here show in the game's Mods menu (F1): make them in OnLoad.</summary>
public static unsafe class Settings
{
    /// <summary>A setting that is on or off.</summary>
    /// <param name="key">Its name in the settings' file.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="value">Its value until the player changes it.</param>
    public static Setting<bool> Toggle(string key, string label, bool value = false) => new Setting<bool>(
        key, () => Get(key, value ? 1 : 0) != 0, v => Set(key, v ? 1 : 0)).Show(label, OptionType.Bool, value ? 1 : 0, 0, 1, 1);

    /// <summary>A whole number.</summary>
    /// <param name="key">Its name in the settings' file.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="value">Its value until the player changes it.</param>
    /// <param name="min">The least it can be.</param>
    /// <param name="max">The most it can be.</param>
    /// <param name="step">How much a press changes it.</param>
    public static Setting<int> Number(string key, string label, int value, int min, int max, int step = 1) => new Setting<int>(
        key, () => Get(key, value), v => Set(key, v)).Show(label, OptionType.Int, value, min, max, step);

    /// <summary>A number.</summary>
    /// <param name="key">Its name in the settings' file.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="value">Its value until the player changes it.</param>
    /// <param name="min">The least it can be.</param>
    /// <param name="max">The most it can be.</param>
    /// <param name="step">How much a press changes it.</param>
    public static Setting<float> Number(string key, string label, float value, float min, float max, float step = 0.1f) => new Setting<float>(
        key, () => Get(key, value), v => Set(key, v)).Show(label, OptionType.Float, value, min, max, step);

    /// <summary>One of several choices, by its place among them.</summary>
    /// <param name="key">Its name in the settings' file.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="choices">What the menu shows for each choice.</param>
    /// <param name="value">The choice until the player changes it.</param>
    public static Setting<int> Choice(string key, string label, string[] choices, int value = 0)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentOutOfRangeException.ThrowIfZero(choices.Length, nameof(choices));
        return new Setting<int>(key, () => Math.Clamp(Get(key, value), 0, choices.Length - 1), v => Set(key, v))
            .Show(label, OptionType.Choice, value, 0, choices.Length - 1, 1, choices);
    }

    /// <summary>One of the values of an enum, under their names.</summary>
    /// <param name="key">Its name in the settings' file.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="value">The value until the player changes it.</param>
    /// <typeparam name="T">The enum.</typeparam>
    public static Setting<T> Choice<T>(string key, string label, T value)
        where T : struct, Enum
    {
        T[] values = Enum.GetValues<T>();
        int first = Array.IndexOf(values, value);
        ArgumentOutOfRangeException.ThrowIfNegative(first, nameof(value));
        return new Setting<T>(key, () => values[Math.Clamp(Get(key, first), 0, values.Length - 1)], v => Set(key, Array.IndexOf(values, v)))
            .Show(label, OptionType.Choice, first, 0, values.Length - 1, 1, Enum.GetNames<T>());
    }

    /// <summary>A button of the menu.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="label">What the menu shows.</param>
    /// <param name="pressed">Called when the player chooses it.</param>
    public static void Button(string key, string label, Action pressed)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        var button = new Setting<bool>(key, () => false, _ => { });
        button.Changed += _ => pressed();
        _ = button.Show(label, OptionType.Action, 0, 0, 0, 0);
    }

    /// <summary>A whole number of the settings' file, shown in no menu.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">What to return when it is not there.</param>
    public static int Get(string key, int value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        {
            return Table->Config->GetInt(Self, text, value);
        }
    }

    /// <summary>A number of the settings' file.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">What to return when it is not there.</param>
    public static float Get(string key, float value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        {
            return Table->Config->GetFloat(Self, text, value);
        }
    }

    /// <summary>A text of the settings' file.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">What to return when it is not there.</param>
    public static string Get(string key, string value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        fixed (byte* fallback = NativeText.Bytes(value))
        {
            return NativeText.Read(Table->Config->GetString(Self, text, fallback)) ?? value;
        }
    }

    /// <summary>Changes a whole number of the settings' file.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">Its value.</param>
    public static void Set(string key, int value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        {
            Table->Config->SetInt(Self, text, value);
        }
    }

    /// <summary>Changes a number of the settings' file.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">Its value.</param>
    public static void Set(string key, float value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        {
            Table->Config->SetFloat(Self, text, value);
        }
    }

    /// <summary>Changes a text of the settings' file.</summary>
    /// <param name="key">Its name.</param>
    /// <param name="value">Its value, in one line.</param>
    public static void Set(string key, string value)
    {
        fixed (byte* text = NativeText.Bytes(key))
        fixed (byte* valueText = NativeText.Bytes(value))
        {
            Table->Config->SetString(Self, text, valueText);
        }
    }

    /// <summary>Writes the file now, rather than within seconds of a change.</summary>
    public static void Save() => Table->Config->Save(Self);
}
