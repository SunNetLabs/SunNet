using System.Numerics;

namespace SunNet;

/// <summary>A controller this frame, before any mod changed it.</summary>
/// <param name="IsConnected">It is there.</param>
/// <param name="Held">The buttons held.</param>
/// <param name="Pressed">The buttons pressed this frame.</param>
/// <param name="Released">The buttons let go this frame.</param>
/// <param name="Stick">The control stick: -1 to 1 each way, up and right positive.</param>
/// <param name="CStick">The C stick, the same way.</param>
/// <param name="TriggerL">How far the left trigger is pressed, 0 to 1.</param>
/// <param name="TriggerR">How far the right trigger is pressed, 0 to 1.</param>
public readonly record struct Pad(
    bool IsConnected, PadButtons Held, PadButtons Pressed, PadButtons Released, Vector2 Stick, Vector2 CStick, float TriggerL, float TriggerR)
{
    /// <summary>All of these buttons are held.</summary>
    /// <param name="buttons">The buttons.</param>
    public bool IsDown(PadButtons buttons) => (Held & buttons) == buttons;

    /// <summary>One of these buttons was pressed this frame.</summary>
    /// <param name="buttons">The buttons.</param>
    public bool WasPressed(PadButtons buttons) => (Pressed & buttons) != 0;
}
