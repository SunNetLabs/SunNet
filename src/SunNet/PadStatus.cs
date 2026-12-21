using System.Runtime.InteropServices;

namespace SunNet;

/// <summary>A controller as the game reads it.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct PadStatus
{
    /// <summary>The buttons held.</summary>
    public PadButtons Buttons { get; set; }

    /// <summary>The control stick, right positive: -128 to 127.</summary>
    public sbyte StickX { get; set; }

    /// <summary>The control stick, up positive: -128 to 127.</summary>
    public sbyte StickY { get; set; }

    /// <summary>The C stick, right positive: -128 to 127.</summary>
    public sbyte CStickX { get; set; }

    /// <summary>The C stick, up positive: -128 to 127.</summary>
    public sbyte CStickY { get; set; }

    /// <summary>The left trigger: 0 to 255.</summary>
    public byte TriggerL { get; set; }

    /// <summary>The right trigger: 0 to 255.</summary>
    public byte TriggerR { get; set; }

    /// <summary>How far A is pressed: 0 to 255.</summary>
    public byte AnalogA { get; set; }

    /// <summary>How far B is pressed: 0 to 255.</summary>
    public byte AnalogB { get; set; }

    /// <summary>0 when the controller is connected.</summary>
    public sbyte Error { get; set; }
}
