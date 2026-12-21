using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Native;

namespace SunNet.Hosting;

/// <summary>A line of the game's Mods menu. Made with <see cref="Settings"/>.</summary>
public abstract unsafe class MenuOption
{
    // The game is given a place in this list, never used again: it may still hold the line of a mod loaded again.
    private static readonly List<MenuOption?> All = [];

    private protected MenuOption(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
    }

    /// <summary>Its name in the settings' file.</summary>
    public string Key { get; }

    internal static void ForgetAll() => CollectionsMarshal.AsSpan(All).Clear();

    private protected abstract void OnChanged();

    private protected void AddToMenu(string label, OptionType type, float value, float min, float max, float step, string[] choices)
    {
        // The game copies the texts.
        byte** choiceTexts = stackalloc byte*[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            choiceTexts[i] = (byte*)Marshal.StringToCoTaskMemUTF8(choices[i]);
        }

        fixed (byte* key = NativeText.Bytes(Key))
        fixed (byte* labelText = NativeText.Bytes(label))
        {
            var option = new SmsOption
            {
                Size = (uint)sizeof(SmsOption),
                Key = key,
                Label = labelText,
                Type = (int)type,
                Def = value,
                Min = min,
                Max = max,
                Step = step,
                Choices = choiceTexts,
                ChoiceCount = choices.Length,
                OnChange = &Change,
                User = (void*)All.Count,
            };
            All.Add(this);
            if (NativeApi.Table->Config->AddOption(NativeApi.Self, &option) == 0)
            {
                Log.Warn($"The game does not show the setting {Key} in its menu.");
            }
        }

        for (int i = 0; i < choices.Length; i++)
        {
            Marshal.FreeCoTaskMem((nint)choiceTexts[i]);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Change(SmsMod* mod, byte* key, void* user)
    {
        try
        {
            GameThread.Enter();
            All[(int)user]?.OnChanged();
        }
        catch (Exception e)
        {
            Log.Error($"The mod failed as {NativeText.Read(key)} changed", e);
        }
    }
}
