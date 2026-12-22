using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Mario. Without a stage there is none: what is read is zero, and what is set is forgotten.</summary>
public static unsafe class Player
{
    /// <summary>Mario is there.</summary>
    public static bool Exists => Get().Valid != 0;

    /// <summary>The game's object for him.</summary>
    public static GameObject Object => new(Get().Object);

    /// <summary>Where he is.</summary>
    public static Vector3 Position
    {
        get => Get().Position;
        set => _ = Table->Player->SetPosition(&value);
    }

    /// <summary>How he moves, in units a tick.</summary>
    public static Vector3 Velocity
    {
        get => Get().Velocity;
        set => _ = Table->Player->SetVelocity(&value);
    }

    /// <summary>How fast he goes the way he faces, in units a tick.</summary>
    public static float ForwardSpeed
    {
        get => Get().ForwardSpeed;
        set => _ = Table->Player->SetForwardSpeed(value);
    }

    /// <summary>The way he faces, in degrees: 0 faces +Z, 90 faces +X.</summary>
    public static float Yaw
    {
        get => Get().Yaw;
        set => _ = Table->Player->SetYaw(value);
    }

    /// <summary>The way he faces, as a direction across the ground.</summary>
    public static Vector3 Forward
    {
        get
        {
            (float sin, float cos) = MathF.SinCos(Yaw * MathF.PI / 180);
            return new Vector3(sin, 0, cos);
        }
    }

    /// <summary>His health, 0 to <see cref="MaxHealth"/>. Setting it to 0 does not take a life: <see cref="Hurt"/> does.</summary>
    public static int Health
    {
        get => Get().Health;
        set => _ = Table->Player->SetHealth(value);
    }

    /// <summary>The most health he can have.</summary>
    public static int MaxHealth => Get().MaxHealth;

    /// <summary>The water FLUDD has, 0 to <see cref="MaxWater"/>.</summary>
    public static int Water
    {
        get => Get().Water;
        set => _ = Table->Player->SetWater(value);
    }

    /// <summary>The most water FLUDD can have.</summary>
    public static int MaxWater => Get().MaxWater;

    /// <summary>What he is doing. The game may refuse what is asked.</summary>
    public static MarioStatus Status
    {
        get => (MarioStatus)Get().Status;
        set => _ = SetStatus(value);
    }

    /// <summary>How long he has been doing it, in ticks.</summary>
    public static uint StatusTicks => Get().StatusTimer;

    /// <summary>He is on the ground.</summary>
    public static bool IsOnGround => Get().OnGround != 0;

    /// <summary>He is in the water.</summary>
    public static bool IsInWater => Get().InWater != 0;

    /// <summary>He rides Yoshi.</summary>
    public static bool IsOnYoshi => Get().OnYoshi != 0;

    /// <summary>He blinks after a hurt: nothing hurts him.</summary>
    public static bool IsInvincible => Get().Invincible != 0;

    /// <summary>The height of the floor below him.</summary>
    /// <remarks>What the header calls a place is three heights in the game: a roof, the floor and the water.</remarks>
    public static float FloorHeight => Get().Floor.Y;

    /// <summary>The height of the water where he is, the floor's when there is none.</summary>
    public static float WaterHeight => Get().Floor.Z;

    /// <summary>How much faster he falls each tick.</summary>
    public static float Gravity => Get().Gravity;

    /// <summary>The way the stick asks him to go, in degrees.</summary>
    public static float IntendedYaw => Get().IntendedYaw;

    /// <summary>How far the stick is pushed, 0 to 1.</summary>
    public static float IntendedSpeed => Get().IntendedSpeed;

    /// <summary>He has FLUDD.</summary>
    public static bool HasFludd
    {
        get => Get().HasFludd != 0;
        set => _ = Table->Player->SetFludd(value ? 1 : 0);
    }

    /// <summary>The nozzle FLUDD has out. Handlers of <see cref="Events.PlayerNozzle"/> may refuse another.</summary>
    public static Nozzle Nozzle
    {
        get => (Nozzle)Get().CurrentNozzle;
        set => _ = SetNozzle(value);
    }

    /// <summary>The nozzle FLUDD swaps to.</summary>
    public static Nozzle SecondNozzle => (Nozzle)Get().Nozzle;

    /// <summary>He wears the aloha shirt.</summary>
    public static bool HasShirt
    {
        get => Get().Shirt != 0;
        set => _ = Table->Player->SetOutfit(value ? 1 : 0, -1, -1);
    }

    /// <summary>He wears the sunglasses.</summary>
    public static bool HasSunglasses
    {
        get => Get().Sunglasses != 0;
        set => _ = Table->Player->SetOutfit(-1, value ? 1 : 0, -1);
    }

    /// <summary>He wears the diving helmet.</summary>
    public static bool HasHelmet
    {
        get => Get().Helmet != 0;
        set => _ = Table->Player->SetOutfit(-1, -1, value ? 1 : 0);
    }

    /// <summary>His model. Mod API 1.9.</summary>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static ActorModel Model => Part(SmsConstants.PartsMario);

    /// <summary>Yoshi's model: none until he hatches. Mod API 1.9.</summary>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static ActorModel YoshiModel => Part(SmsConstants.PartsYoshi);

    /// <summary>FLUDD's model. Mod API 1.9.</summary>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static ActorModel FluddModel => Part(SmsConstants.PartsFludd);

    /// <summary>Asks him to do something, as the game does.</summary>
    /// <param name="status">What.</param>
    /// <param name="argument">What the game takes with it.</param>
    /// <returns>False when the game refuses.</returns>
    public static bool SetStatus(MarioStatus status, uint argument = 0) => Table->Player->SetStatus((uint)status, argument) != 0;

    /// <summary>Switches FLUDD to a nozzle.</summary>
    /// <param name="nozzle">The nozzle.</param>
    /// <param name="animate">Shows the change.</param>
    /// <returns>Whether FLUDD has it out now.</returns>
    public static bool SetNozzle(Nozzle nozzle, bool animate = true) => Table->Player->SetNozzle((int)nozzle, animate ? 1 : 0) != 0;

    /// <summary>Has his body and FLUDD face a way whichever way he walks, until <see cref="StopAiming"/>.</summary>
    /// <param name="yaw">The way, in degrees as <see cref="Yaw"/>.</param>
    /// <param name="pitch">How far up FLUDD tilts, in degrees.</param>
    public static bool Aim(float yaw, float pitch)
    {
        Undo.Note(nameof(Aim), StopAiming);
        return Table->Player->SetAim(1, yaw, pitch) != 0;
    }

    /// <summary>Gives him his own aim back.</summary>
    public static void StopAiming() => _ = Table->Player->SetAim(0, 0, 0);

    /// <summary>Leaves parts of him out of the picture, until this mod is unloaded.</summary>
    /// <param name="parts">All the parts this mod hides: none shows them again.</param>
    public static bool HideParts(PlayerParts parts)
    {
        Undo.Note(nameof(HideParts), static () => HideParts(PlayerParts.None));
        return Table->Player->SetHiddenParts((uint)parts) != 0;
    }

    /// <summary>Takes health the game's own way: with none left he loses a life. Under water it takes air.</summary>
    /// <param name="points">How much.</param>
    public static bool Hurt(int points = 1) => Table->Player->Hurt(points) != 0;

    /// <summary>Burns him, as fire does.</summary>
    /// <returns>Whether he starts burning.</returns>
    public static bool Burn() => Table->Player->Burn() != 0;

    /// <summary>Changes the height his fall counts from: a landing from no higher never stuns him.</summary>
    /// <param name="height">The height.</param>
    public static bool SetFallStart(float height) => Table->Player->SetFallStart(height) != 0;

    /// <summary>Draws him laid along the ground below, as in the game's own slides, whatever he is doing. Mod API 1.9.</summary>
    /// <param name="on">Whether to, until this mod is unloaded.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool SetGroundTilt(bool on)
    {
        Need(Table->Player, &Table->Player->SetGroundTilt);
        Undo.Note(nameof(SetGroundTilt), static () => SetGroundTilt(false));
        return Table->Player->SetGroundTilt(on ? 1 : 0) != 0;
    }

    /// <summary>Changes how his slide carries him on his belly or as he slips. On flat ground it dies away: ask each tick to keep it going. Mod API 1.9.</summary>
    /// <param name="velocity">How, in units a frame. Its height does not count.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool SetSlideVelocity(Vector3 velocity)
    {
        Need(Table->Player, &Table->Player->SetSlideVelocity);
        return Table->Player->SetSlideVelocity(&velocity) != 0;
    }

    /// <summary>Gives Yoshi's body a colour whatever fruit he ate, until this mod is unloaded. Mod API 1.9.</summary>
    /// <param name="color">The colour, or null for the fruit's again.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static bool SetYoshiColor(Color? color)
    {
        Need(Table->Parts);
        Undo.Note(nameof(SetYoshiColor), static () => SetYoshiColor(null));
        return Table->Parts->YoshiColor(color?.Rgba ?? 0) != 0;
    }

    private static ActorModel Part(int which)
    {
        Need(Table->Parts);
        return new ActorModel(Table->Parts->PlayerPart(which));
    }

    private static SmsPlayer Get()
    {
        var player = new SmsPlayer { Size = (uint)sizeof(SmsPlayer) };
        return Table->Player->Get(&player) != 0 ? player : default;
    }
}
