using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Draws over the game, in a handler of <see cref="Events.Draw"/> only (or <see cref="Events.DrawUnderHud"/>, for shapes and text).</summary>
/// <remarks>The canvas is 480 high whatever the window's size, and as wide as the picture: 640 at 4:3, about 853 at 16:9.</remarks>
public static unsafe class Draw
{
    /// <summary>The size of the canvas.</summary>
    public static Vector2 CanvasSize
    {
        get
        {
            float width, height;
            Table->Draw->Canvas(&width, &height);
            return new Vector2(width, height);
        }
    }

    /// <summary>A filled rectangle.</summary>
    /// <param name="area">Where.</param>
    /// <param name="color">Its colour.</param>
    public static void Rect(Rect area, Color color) => Table->Draw->Rect(area.X, area.Y, area.Width, area.Height, color.Rgba);

    /// <summary>The outline of a rectangle.</summary>
    /// <param name="area">Where.</param>
    /// <param name="thickness">How thick the line is.</param>
    /// <param name="color">Its colour.</param>
    public static void RectOutline(Rect area, float thickness, Color color) =>
        Table->Draw->RectOutline(area.X, area.Y, area.Width, area.Height, thickness, color.Rgba);

    /// <summary>A rectangle going from a colour to another.</summary>
    /// <param name="area">Where.</param>
    /// <param name="top">The colour of its top.</param>
    /// <param name="bottom">The colour of its bottom.</param>
    public static void RectGradient(Rect area, Color top, Color bottom) =>
        Table->Draw->RectGradient(area.X, area.Y, area.Width, area.Height, top.Rgba, bottom.Rgba);

    /// <summary>A line.</summary>
    /// <param name="from">Its start.</param>
    /// <param name="to">Its end.</param>
    /// <param name="thickness">How thick it is.</param>
    /// <param name="color">Its colour.</param>
    public static void Line(Vector2 from, Vector2 to, float thickness, Color color) =>
        Table->Draw->Line(from.X, from.Y, to.X, to.Y, thickness, color.Rgba);

    /// <summary>A filled triangle.</summary>
    /// <param name="a">A corner.</param>
    /// <param name="b">Another corner.</param>
    /// <param name="c">The last corner.</param>
    /// <param name="color">Its colour.</param>
    public static void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) =>
        Table->Draw->Triangle(a.X, a.Y, b.X, b.Y, c.X, c.Y, color.Rgba);

    /// <summary>A filled circle.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="color">Its colour.</param>
    public static void Circle(Vector2 center, float radius, Color color) => Table->Draw->Circle(center.X, center.Y, radius, color.Rgba);

    /// <summary>The outline of a circle.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="thickness">How thick the line is.</param>
    /// <param name="color">Its colour.</param>
    public static void CircleOutline(Vector2 center, float radius, float thickness, Color color) =>
        Table->Draw->CircleOutline(center.X, center.Y, radius, thickness, color.Rgba);

    /// <summary>Text, in the letters of ASCII: others show as question marks. A line break starts a new line.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">Its top left, or its top middle or right as the options say.</param>
    /// <param name="size">The height of a line.</param>
    /// <param name="color">Its colour.</param>
    /// <param name="options">How it is drawn.</param>
    /// <returns>Its width.</returns>
    public static float Text(string text, Vector2 position, float size, Color color, TextOptions options = TextOptions.Shadow)
    {
        fixed (byte* bytes = NativeText.Bytes(text))
        {
            return Table->Draw->Text(position.X, position.Y, size, color.Rgba, (int)options, bytes);
        }
    }

    /// <summary>The width text would have.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The height of a line.</param>
    public static float MeasureText(string text, float size)
    {
        fixed (byte* bytes = NativeText.Bytes(text))
        {
            return Table->Draw->TextWidth(size, bytes);
        }
    }

    /// <summary>An image, in its own colours.</summary>
    /// <param name="image">The image.</param>
    /// <param name="area">Where.</param>
    public static void Image(Image image, Rect area) => Image(image, area, Color.White);

    /// <summary>An image, multiplied by a colour.</summary>
    /// <param name="image">The image.</param>
    /// <param name="area">Where.</param>
    /// <param name="tint">The colour.</param>
    public static void Image(Image image, Rect area, Color tint)
    {
        ArgumentNullException.ThrowIfNull(image);
        Table->Draw->Image(image.Handle, area.X, area.Y, area.Width, area.Height, tint.Rgba);
    }

    /// <summary>A part of an image: an icon of a sheet, a frame of an animation.</summary>
    /// <param name="image">The image.</param>
    /// <param name="part">The part, in the image's pixels.</param>
    /// <param name="area">Where.</param>
    /// <param name="tint">The colour it is multiplied by, white for its own.</param>
    public static void ImagePart(Image image, Rect part, Rect area, Color tint)
    {
        ArgumentNullException.ThrowIfNull(image);
        float left = part.X / image.Width, top = part.Y / image.Height;
        float right = (part.X + part.Width) / image.Width, bottom = (part.Y + part.Height) / image.Height;
        Table->Draw->ImageRegion(image.Handle, area.X, area.Y, area.Width, area.Height, left, top, right, bottom, tint.Rgba);
    }

    /// <summary>Draws only inside a rectangle until what it returns is disposed of: <c>using (Draw.Clip(area)) { ... }</c>.</summary>
    /// <param name="area">The rectangle.</param>
    public static DrawClip Clip(Rect area) => new(area);

    /// <summary>A line of the world, over the scene.</summary>
    /// <param name="from">Its start.</param>
    /// <param name="to">Its end.</param>
    /// <param name="thickness">How thick it is.</param>
    /// <param name="color">Its colour.</param>
    public static void WorldLine(Vector3 from, Vector3 to, float thickness, Color color) =>
        Table->Draw->WorldLine(&from, &to, thickness, color.Rgba);

    /// <summary>The edges of a box of the world, over the scene.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="halfSize">Half of its size each way.</param>
    /// <param name="thickness">How thick the lines are.</param>
    /// <param name="color">Its colour.</param>
    public static void WorldBox(Vector3 center, Vector3 halfSize, float thickness, Color color) =>
        Table->Draw->WorldBox(&center, &halfSize, thickness, color.Rgba);

    /// <summary>A level ring of the world, over the scene.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="thickness">How thick the line is.</param>
    /// <param name="color">Its colour.</param>
    public static void WorldRing(Vector3 center, float radius, float thickness, Color color) =>
        Table->Draw->WorldRing(&center, radius, thickness, color.Rgba);

    /// <summary>Text standing on a place of the world.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The place, at the middle of its bottom.</param>
    /// <param name="size">The height of a line.</param>
    /// <param name="color">Its colour.</param>
    /// <param name="scaled">Smaller the further it is.</param>
    /// <param name="options">How it is drawn.</param>
    /// <returns>Whether it is drawn.</returns>
    public static bool WorldText(string text, Vector3 position, float size, Color color, bool scaled = true, TextOptions options = TextOptions.Shadow)
    {
        fixed (byte* bytes = NativeText.Bytes(text))
        {
            return Table->Draw->WorldText(&position, size, scaled ? 1 : 0, color.Rgba, (int)options, bytes) != 0;
        }
    }

    /// <summary>A place for a panel this frame, clear of the game's HUD and of the panels of the other mods. Ask each frame.</summary>
    /// <param name="anchor">The side or corner it is at.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    /// <returns>Null when there is no room left.</returns>
    public static Rect? Panel(Anchor anchor, float width, float height)
    {
        Rect place;
        return Table->Draw->HudSlot(Self, (int)anchor, width, height, &place) != 0 ? place : null;
    }
}
