using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The multiplayer game this one is in.</summary>
/// <remarks>Only the host has a say in the players' games: a server mod ("side = server" in its mod.ini) runs there, and players join with the plain game.</remarks>
public static unsafe class Net
{
    /// <summary>The most players a game has.</summary>
    public const int MaxPlayers = SmsConstants.NetMaxPlayers;

    private const int LookSize = 512;

    /// <summary>This game's part in it.</summary>
    public static NetRole Role => (NetRole)Table->Net->Role();

    /// <summary>This game is the host.</summary>
    public static bool IsHost => Role == NetRole.Host;

    /// <summary>The host is a server, not a player.</summary>
    public static bool IsDedicated => Table->Net->Dedicated() != 0;

    /// <summary>The slot of this game's player, or null before it has one.</summary>
    public static int? LocalSlot => Table->Net->LocalSlot() is >= 0 and int slot ? slot : null;

    /// <summary>The number of the stage session played, 0 for none.</summary>
    public static uint Session => Table->Net->Session();

    /// <summary>The players in the game, a server's slot left out.</summary>
    public static NetPlayer[] Players
    {
        get
        {
            uint slots = Table->Net->Players();
            var players = new List<NetPlayer>(MaxPlayers);
            for (int slot = 0; slot < MaxPlayers; slot++)
            {
                if ((slots & (1u << slot)) != 0 && PlayerAt(slot) is { IsServer: false } player)
                {
                    players.Add(player);
                }
            }

            return [.. players];
        }
    }

    /// <summary>Whether the players bump into each other. The host may change it.</summary>
    public static bool PlayersCollide
    {
        get => Table->Net->Collision() != 0;
        set => _ = Table->Net->SetCollision(value ? 1 : 0);
    }

    /// <summary>Commands for every player.</summary>
    public static NetTarget Everyone => new(SmsConstants.NetAll);

    /// <summary>Commands for one player.</summary>
    /// <param name="slot">Their slot.</param>
    public static NetTarget Only(int slot)
    {
        CheckSlot(slot);
        return new NetTarget(1u << slot);
    }

    /// <summary>The player of a slot, or null.</summary>
    /// <param name="slot">The slot, from 0.</param>
    public static NetPlayer? PlayerAt(int slot)
    {
        var player = new SmsNetPlayer { Size = (uint)sizeof(SmsNetPlayer) };
        return Table->Net->Player(slot, &player) == 0 ? null
            : new NetPlayer
            {
                Slot = player.Slot,
                IsServer = player.Server != 0,
                Name = NativeText.Read(player.Name, 24),
                Character = (NetCharacter)player.Character,
                Color = new Color(player.Color),
                IsInStage = player.InStage != 0,
                Position = player.Position,
                Yaw = player.Yaw,
                States = (NetPlayerStates)player.Flags,
                Ping = player.Ping < 0 ? null : player.Ping,
                GameVersion = NativeText.Read(player.GameVersion, 32),
                ApiVersion = new Version((int)(player.ApiVersion >> 16), (int)(player.ApiVersion & 0xFFFF)),
                Pad = player.Pad,
            };
    }

    /// <summary>Takes everyone to a stage, afresh. For the host.</summary>
    /// <param name="area">The stage.</param>
    /// <param name="episode">The episode, from 0.</param>
    public static bool LoadStage(Area area, int episode = 0) => Table->Net->LoadStage((int)area, episode) != 0;

    /// <summary>Says what the launcher's list of games shows. For the host.</summary>
    /// <param name="mode">The game's mode, 15 letters at most.</param>
    /// <param name="status">A line of its state.</param>
    public static void SetListing(string mode, string status)
    {
        fixed (byte* modeText = NativeText.Bytes(mode))
        fixed (byte* statusText = NativeText.Bytes(status))
        {
            Table->Net->SetMode(modeText);
            Table->Net->SetStatus(statusText);
        }
    }

    /// <summary>The colours of a player: "hat=2fa846;shirt=2fa846;fluddBody=...". For the host.</summary>
    /// <param name="slot">Their slot.</param>
    public static string LookOf(int slot)
    {
        byte* look = stackalloc byte[LookSize];
        int length = Table->Net->Look(slot, look, LookSize);
        return length <= 0 ? "" : NativeText.Read(look, LookSize);
    }

    /// <summary>Changes the colours of a player in every game. For the host.</summary>
    /// <param name="slot">Their slot.</param>
    /// <param name="look">The colours, or null for their own.</param>
    public static bool SetLook(int slot, string? look)
    {
        fixed (byte* text = NativeText.Bytes(look))
        {
            return Table->Net->SetLook(slot, text) != 0;
        }
    }

    /// <summary>Changes where a player comes back in the session. For the host.</summary>
    /// <param name="slot">Their slot.</param>
    /// <param name="kind">How they come back, none for the stage's own way.</param>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way they face, in degrees.</param>
    public static bool SetRespawn(int slot, NetRespawnKind kind, Vector3 position = default, float yaw = 0) =>
        Table->Net->SetRespawn(slot, (int)kind, &position, yaw) != 0;

    /// <summary>Leaves whether players bump into each other to the host's settings again.</summary>
    public static bool ResetCollision() => Table->Net->SetCollision(-1) != 0;

    internal static void CheckSlot(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, MaxPlayers);
    }
}
