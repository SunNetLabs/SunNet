using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>FLUDD held in front of the view, for a camera in first person.</summary>
public static unsafe class HeldFludd
{
    /// <summary>It is held in view now.</summary>
    public static bool IsHeld => State().Held != 0;

    /// <summary>The camera of a mod in first person is on, as that mod says with <see cref="SetFirstPerson"/>.</summary>
    public static bool IsFirstPerson => State().FirstPerson != 0;

    /// <summary>The zoom a mod asks for with <see cref="SetZoom"/>, or null.</summary>
    public static (float FieldOfView, ZoomOptions Options)? Zoom
    {
        get
        {
            SmsHeldFluddState state = State();
            return state.ZoomFovy > 0 ? (state.ZoomFovy, (ZoomOptions)state.ZoomFlags) : null;
        }
    }

    /// <summary>The game draws the scope of a zoom itself.</summary>
    public static bool GameDrawsScope => State().GameScope != 0;

    /// <summary>Holds it in view.</summary>
    /// <param name="offset">Where its nozzle's tip is from the camera: right, down and forward.</param>
    /// <param name="scale">Its size, 1 for its own.</param>
    /// <param name="aim">How far ahead the point it aims at is.</param>
    /// <returns>Whether Mario is there.</returns>
    public static bool Hold(Vector3 offset, float scale, float aim)
    {
        Undo.Note(nameof(Hold), Release);
        return Table->HeldFludd->Set(1, offset.X, offset.Y, offset.Z, scale, aim) != 0;
    }

    /// <summary>Puts it back on his back.</summary>
    public static void Release() => _ = Table->HeldFludd->Set(0, 0, 0, 0, 0, 0);

    /// <summary>Tells the other mods whether this one's camera in first person is on.</summary>
    /// <param name="on">Whether it is.</param>
    public static bool SetFirstPerson(bool on)
    {
        Undo.Note(nameof(SetFirstPerson), static () => SetFirstPerson(false));
        return Table->HeldFludd->SetView(on ? 1 : 0) != 0;
    }

    /// <summary>Asks the mod with the camera for a zoom.</summary>
    /// <param name="fieldOfView">What the camera should see from top to bottom, in degrees. 0 for no zoom.</param>
    /// <param name="options">How.</param>
    public static bool SetZoom(float fieldOfView, ZoomOptions options = ZoomOptions.None)
    {
        Undo.Note(nameof(SetZoom), static () => SetZoom(0));
        return Table->HeldFludd->SetZoom(fieldOfView, (int)options) != 0;
    }

    /// <summary>How the mouse moved since the last call, in pixels, right and down positive. Null when the game does not hold it (its mouse camera, F10).</summary>
    public static Vector2? TakeMouse()
    {
        float x, y;
        return Table->HeldFludd->TakeMouse(&x, &y) != 0 ? new Vector2(x, y) : null;
    }

    /// <summary>Kicks it back as from a shot.</summary>
    /// <param name="amount">How hard, 0 to 1.</param>
    public static void Kick(float amount) => Table->HeldFludd->Kick(amount);

    /// <summary>Where the view it points along starts, and its way. Null when it is not held.</summary>
    public static (Vector3 Eye, Vector3 Forward)? Aim()
    {
        Vector3 eye, forward;
        return Table->HeldFludd->Aim(&eye, &forward) != 0 ? (eye, forward) : null;
    }

    /// <summary>Shows it in a picture instead of its own.</summary>
    /// <param name="texture">The picture, or null for its own again.</param>
    /// <param name="player">Whose FLUDD, in split screen: 0 or 1.</param>
    public static bool Dress(Texture? texture, int player = 0)
    {
        Undo.Note((nameof(Dress), player), () => Dress(null, player));
        return Table->HeldFludd->Dress(player, texture?.Handle ?? 0) != 0;
    }

    /// <summary>Poses it for this tick: ask each tick.</summary>
    /// <param name="pose">How it is held.</param>
    /// <param name="pump">Where its pump is, 0 to 1, or -1 to leave it.</param>
    /// <param name="distance">How far ahead it is held, 0 to leave it.</param>
    /// <param name="player">Whose FLUDD, in split screen: 0 or 1.</param>
    public static bool Pose(HeldFluddPose pose, float pump = -1, float distance = 0, int player = 0) =>
        Table->HeldFludd->Pose(player, (int)pose, pump, distance) != 0;

    private static SmsHeldFluddState State()
    {
        var state = new SmsHeldFluddState { Size = (uint)sizeof(SmsHeldFluddState) };
        return Table->HeldFludd->GetState(&state) != 0 ? state : default;
    }
}
