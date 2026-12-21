using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The controllers and the keyboard. <see cref="Events.PadRead"/> is where to change what the game reads.</summary>
public static unsafe class Input
{
    /// <summary>The id of the mod whose menu has the controllers and the keyboard, or null.</summary>
    public static string? CapturedBy => NativeText.Read(Table->Input->CapturedBy());

    /// <summary>A controller.</summary>
    /// <param name="port">Which, from 0 to 3.</param>
    public static Pad Pad(int port = 0)
    {
        var pad = new SmsPad { Size = (uint)sizeof(SmsPad) };
        return Table->Input->Pad(port, &pad) == 0 ? default
            : new Pad(
                pad.Connected != 0, (PadButtons)pad.Held, (PadButtons)pad.Pressed, (PadButtons)pad.Released,
                new Vector2(pad.StickX, pad.StickY), new Vector2(pad.CstickX, pad.CstickY), pad.TriggerL, pad.TriggerR);
    }

    /// <summary>A key is held.</summary>
    /// <param name="key">The key.</param>
    public static bool IsDown(Key key) => Table->Input->KeyDown((int)key) != 0;

    /// <summary>A key was pressed this frame.</summary>
    /// <param name="key">The key.</param>
    public static bool WasPressed(Key key) => Table->Input->KeyPressed((int)key) != 0;

    /// <summary>The name of a key, to show the player.</summary>
    /// <param name="key">The key.</param>
    public static string NameOf(Key key) => NativeText.Read(Table->Input->KeyName((int)key)) ?? "";

    /// <summary>The key of a name, or <see cref="Key.None"/>.</summary>
    /// <param name="name">The name: "F3", "Space", "Left Shift".</param>
    public static Key FindKey(string name)
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            return (Key)Math.Max(Table->Input->KeyFromName(text), 0);
        }
    }

    /// <summary>The key of an action. The log warns when the game or another mod has it too.</summary>
    /// <param name="action">The action, in lower case: the player changes its key with "key.action" in the mod's settings.</param>
    /// <param name="key">The key it has until then.</param>
    public static KeyBinding Bind(string action, Key key)
    {
        fixed (byte* actionText = NativeText.Bytes(action))
        fixed (byte* keyText = NativeText.Bytes(NameOf(key)))
        {
            return new KeyBinding((Key)Math.Max(Table->Input->BindKey(Self, actionText, keyText), 0));
        }
    }

    /// <summary>Takes the controllers and the keyboard from the game, while a menu of the mod is open.</summary>
    /// <returns>False when another mod has them.</returns>
    public static bool Capture()
    {
        Undo.Note(nameof(Capture), Release);
        return Table->Input->Capture(Self, 1) != 0;
    }

    /// <summary>Gives them back.</summary>
    public static void Release() => _ = Table->Input->Capture(Self, 0);
}
