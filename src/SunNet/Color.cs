namespace SunNet;

/// <summary>A colour.</summary>
/// <param name="Rgba">Its parts, as 0xRRGGBBAA.</param>
public readonly record struct Color(uint Rgba)
{
    /// <summary>A colour from its parts, 0 to 255 each.</summary>
    /// <param name="red">How red it is.</param>
    /// <param name="green">How green it is.</param>
    /// <param name="blue">How blue it is.</param>
    /// <param name="alpha">How opaque it is.</param>
    public Color(byte red, byte green, byte blue, byte alpha = 255)
        : this(((uint)red << 24) | ((uint)green << 16) | ((uint)blue << 8) | alpha)
    {
    }

    /// <summary>White.</summary>
    public static Color White => new(0xFFFFFFFF);

    /// <summary>Black.</summary>
    public static Color Black => new(0x000000FF);

    /// <summary>Gray.</summary>
    public static Color Gray => new(0x808080FF);

    /// <summary>Red.</summary>
    public static Color Red => new(0xFF3030FF);

    /// <summary>Orange.</summary>
    public static Color Orange => new(0xFF9020FF);

    /// <summary>Yellow.</summary>
    public static Color Yellow => new(0xFFE040FF);

    /// <summary>Green.</summary>
    public static Color Green => new(0x40D050FF);

    /// <summary>Cyan.</summary>
    public static Color Cyan => new(0x40D8FFFF);

    /// <summary>Blue.</summary>
    public static Color Blue => new(0x3070FFFF);

    /// <summary>Purple.</summary>
    public static Color Purple => new(0xA050F0FF);

    /// <summary>Pink.</summary>
    public static Color Pink => new(0xFF70B8FF);

    /// <summary>No colour at all.</summary>
    public static Color Transparent => default;

    /// <summary>How red it is.</summary>
    public byte R => (byte)(Rgba >> 24);

    /// <summary>How green it is.</summary>
    public byte G => (byte)(Rgba >> 16);

    /// <summary>How blue it is.</summary>
    public byte B => (byte)(Rgba >> 8);

    /// <summary>How opaque it is.</summary>
    public byte A => (byte)Rgba;

    /// <summary>The same colour, more or less opaque.</summary>
    /// <param name="alpha">0 unseen, 255 opaque.</param>
    public Color WithAlpha(byte alpha) => new((Rgba & 0xFFFFFF00) | alpha);
}
