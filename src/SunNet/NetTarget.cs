using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Commands for players' games: <c>Net.Everyone.Banner("Go!", Color.Yellow)</c>, <c>Net.Only(2).Sticky().Hold()</c>. For the host.</summary>
/// <remarks>Each command says whether it went to someone: never in a game that hosts none.</remarks>
public readonly unsafe record struct NetTarget
{
    private readonly uint _slots;

    internal NetTarget(uint slots) => _slots = slots;

    private NetCommandOptions Options { get; init; }

    private uint Delay { get; init; }

    /// <summary>The same players and another.</summary>
    /// <param name="slot">Their slot.</param>
    public NetTarget And(int slot)
    {
        Net.CheckSlot(slot);
        return new NetTarget(_slots | (1u << slot)) { Options = Options, Delay = Delay };
    }

    /// <summary>The same players without one.</summary>
    /// <param name="slot">Their slot.</param>
    public NetTarget Except(int slot)
    {
        Net.CheckSlot(slot);
        return new NetTarget(_slots & ~(1u << slot)) { Options = Options, Delay = Delay };
    }

    /// <summary>Keeps the command for the session: it is carried out for the players who arrive later too.</summary>
    public NetTarget Sticky() => this with { Options = NetCommandOptions.Sticky };

    /// <summary>Sends nothing, and forgets the command of the same kind that was kept.</summary>
    public NetTarget Forget() => this with { Options = NetCommandOptions.Unstick };

    /// <summary>Has the command carried out later, at the same moment in every game.</summary>
    /// <param name="delay">How much later.</param>
    public NetTarget After(TimeSpan delay) => this with { Delay = (uint)Math.Clamp(delay.TotalMilliseconds, 0, uint.MaxValue) };

    /// <summary>Big text in the middle of the screen.</summary>
    /// <param name="text">The text, empty to hide it.</param>
    /// <param name="color">Its colour.</param>
    public bool Banner(string text, Color color) => Send(NetCommandType.Banner, text, [(int)color.Rgba]);

    /// <summary>A line of news at the top, for a few seconds.</summary>
    /// <param name="text">The text.</param>
    public bool Notice(string text) => Send(NetCommandType.Notice, text);

    /// <summary>A line that stays at the top while there is no news.</summary>
    /// <param name="text">The text, empty for none.</param>
    public bool Status(string text) => Send(NetCommandType.Status, text);

    /// <summary>The clock of the HUD.</summary>
    /// <param name="mode">What it does.</param>
    /// <param name="time">The time it shows, and counts on from.</param>
    public bool Timer(NetTimerMode mode, TimeSpan time = default) => Send(NetCommandType.Timer, null, [(int)mode, (int)(time.TotalMilliseconds / 10)]);

    /// <summary>The game's "Ready..." then "Go!".</summary>
    /// <param name="untilGo">When "Go!" comes.</param>
    public bool ReadyGo(TimeSpan untilGo) => Send(NetCommandType.ReadyGo, null, [(int)untilGo.TotalMilliseconds]);

    /// <summary>A sound of the menus.</summary>
    /// <param name="sound">The sound.</param>
    public bool Sound(SystemSound sound) => Send(NetCommandType.Sound, null, [(int)sound]);

    /// <summary>A sound of the game somewhere in the world.</summary>
    /// <param name="id">The game's number for it.</param>
    /// <param name="position">Where.</param>
    public bool Sound(uint id, Vector3 position) => Send(NetCommandType.Sound, null, [(int)id, 1], [position.X, position.Y, position.Z]);

    /// <summary>Music of the game.</summary>
    /// <param name="music">The music. The game's other MSD_BGM_ numbers are good too.</param>
    public bool Music(Music music) => Send(NetCommandType.Music, null, [(int)music]);

    /// <summary>Stops the music a command started.</summary>
    public bool StopMusic() => Send(NetCommandType.Music, null, [0]);

    /// <summary>Puts the players somewhere, as a warp pipe does.</summary>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way they face, in degrees.</param>
    public bool Warp(Vector3 position, float yaw = 0) => Send(NetCommandType.Warp, null, [], [position.X, position.Y, position.Z, yaw]);

    /// <summary>Takes the controls from the players, or gives them back.</summary>
    /// <param name="held">Whether they are taken.</param>
    public bool Hold(bool held = true) => Send(NetCommandType.Hold, null, [held ? 1 : 0]);

    /// <summary>Puts the players on a Blooper of their stage.</summary>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way they face, in degrees.</param>
    /// <param name="firstType">The first actor type it may be: 0x400000C5 is the red one.</param>
    /// <param name="lastType">The last: 0x400000C7 is the green one.</param>
    public bool Mount(Vector3 position, float yaw = 0, uint firstType = 0x400000C5, uint lastType = 0x400000C7) =>
        Send(NetCommandType.Mount, null, [(int)firstType, (int)lastType], [position.X, position.Y, position.Z, yaw]);

    /// <summary>Has the players watch another, out of play.</summary>
    /// <param name="slot">The slot of who they watch, or null to play again.</param>
    public bool Watch(int? slot) => Send(NetCommandType.Watch, null, [slot ?? -1]);

    /// <summary>Shows, hides or removes the actors of the stage of some types.</summary>
    /// <param name="action">What to do.</param>
    /// <param name="firstType">The first actor type: 0x20000013 for the Shines.</param>
    /// <param name="lastType">The last.</param>
    public bool Actors(NetActorsAction action, uint firstType, uint lastType) => Send(NetCommandType.Actors, null, [(int)firstType, (int)lastType, (int)action]);

    /// <summary>Stops an event script of the stage.</summary>
    /// <param name="path">Its path: "/scene/map/sp/gessoride.sb".</param>
    public bool StopScript(string path) => Send(NetCommandType.StopScript, path);

    /// <summary>Keeps the players in the stage: no way out leads anywhere.</summary>
    /// <param name="stay">Whether they are kept.</param>
    public bool Stay(bool stay = true) => Send(NetCommandType.Stay, null, [stay ? 1 : 0]);

    /// <summary>Puts objects of the stage somewhere.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way they face, in degrees.</param>
    public bool PlaceObject(ObjectFilter objects, Vector3 position, float yaw = 0) =>
        Object(objects, NetObjectAction.Place, [position.X, position.Y, position.Z, yaw]);

    /// <summary>Has objects of the stage glide somewhere.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way they face there, in degrees.</param>
    /// <param name="time">How long they take.</param>
    public bool MoveObject(ObjectFilter objects, Vector3 position, float yaw, TimeSpan time) =>
        Object(objects, NetObjectAction.Move, [position.X, position.Y, position.Z, yaw], [(float)time.TotalSeconds]);

    /// <summary>Changes how fast objects of the stage turn or go.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="times">How many times their own speed, 20 at most.</param>
    public bool SetObjectSpeed(ObjectFilter objects, float times) => Object(objects, NetObjectAction.Speed, [times]);

    /// <summary>Puts objects of the stage back to how it loaded them, then some time later in their movement.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="time">How much later, a minute at most.</param>
    public bool SetObjectPhase(ObjectFilter objects, TimeSpan time) => Object(objects, NetObjectAction.Phase, [(float)time.TotalSeconds]);

    /// <summary>Changes the size of objects of the stage.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="scale">Their size along x, y and z, 1 as made.</param>
    public bool ScaleObject(ObjectFilter objects, Vector3 scale) => Object(objects, NetObjectAction.Scale, [scale.X, scale.Y, scale.Z]);

    /// <summary>Turns objects of the stage.</summary>
    /// <param name="objects">Which.</param>
    /// <param name="degrees">How they are turned about x, y and z.</param>
    public bool TurnObject(ObjectFilter objects, Vector3 degrees) => Object(objects, NetObjectAction.Turn, [degrees.X, degrees.Y, degrees.Z]);

    /// <summary>Brings objects of the stage back.</summary>
    /// <param name="objects">Which.</param>
    public bool ShowObject(ObjectFilter objects) => Object(objects, NetObjectAction.Show, []);

    /// <summary>Takes objects out of the stage until they are shown.</summary>
    /// <param name="objects">Which.</param>
    public bool HideObject(ObjectFilter objects) => Object(objects, NetObjectAction.Hide, []);

    /// <summary>Takes objects out of the stage for good.</summary>
    /// <param name="objects">Which.</param>
    public bool RemoveObject(ObjectFilter objects) => Object(objects, NetObjectAction.Kill, []);

    /// <summary>Copies an object of the stage. Most often <see cref="Sticky"/>, for the players who arrive later.</summary>
    /// <param name="id">A number of the mod's own, from 1: <see cref="ObjectFilter.Copy"/> picks the copy.</param>
    /// <param name="original">What to copy: the first it picks when it says no index.</param>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way it faces, in degrees.</param>
    public bool SpawnCopy(int id, ObjectFilter original, Vector3 position, float yaw = 0) => Send(
        NetCommandType.Spawn, original.Kind, [(int)original.FirstType, (int)original.LastType, Math.Max(original.Index, 0), id], [position.X, position.Y, position.Z, yaw]);

    /// <summary>Puts an item in the stage. Most often <see cref="Sticky"/>, for the players who arrive later.</summary>
    /// <param name="id">A number of the mod's own, from 1: <see cref="ObjectFilter.Copy"/> picks the item.</param>
    /// <param name="item">Its name: "coin", "coin_red", "1up", "FruitBanana".</param>
    /// <param name="position">Where.</param>
    /// <param name="yaw">The way it faces, in degrees.</param>
    public bool SpawnItem(int id, string item, Vector3 position, float yaw = 0) =>
        Send(NetCommandType.Spawn, item, [0, 0, 0, id], [position.X, position.Y, position.Z, yaw]);

    /// <summary>The players lose a life.</summary>
    public bool LoseLife() => Player(NetPlayerAction.LoseLife);

    /// <summary>Throws the players.</summary>
    /// <param name="direction">Which way.</param>
    /// <param name="speed">How fast, in units a frame: 40 is a big push.</param>
    public bool Launch(Vector3 direction, float speed) => Player(NetPlayerAction.Launch, 0, [direction.X, direction.Y, direction.Z, speed]);

    /// <summary>Gets the players off a Blooper or Yoshi.</summary>
    public bool Dismount() => Player(NetPlayerAction.Dismount);

    /// <summary>Changes the players' health.</summary>
    /// <param name="health">0 to 8. 0 does not take a life.</param>
    public bool SetHealth(int health) => Player(NetPlayerAction.Health, health);

    /// <summary>Changes the players' water.</summary>
    /// <param name="percent">Of a full tank.</param>
    public bool SetWater(int percent) => Player(NetPlayerAction.Water, percent);

    /// <summary>Gives the players water.</summary>
    /// <param name="percent">Of a full tank, less than 0 to take some.</param>
    public bool AddWater(int percent) => Player(NetPlayerAction.AddWater, percent);

    /// <summary>Changes how fast the players' FLUDD uses water.</summary>
    /// <param name="percent">Of its own rate.</param>
    public bool SetWaterUse(int percent) => Player(NetPlayerAction.WaterUse, percent);

    /// <summary>Switches the players' FLUDD to a nozzle.</summary>
    /// <param name="nozzle">The nozzle.</param>
    public bool SetNozzle(Nozzle nozzle) => Player(NetPlayerAction.Nozzle, (int)nozzle);

    /// <summary>Gives FLUDD to the players, or takes it.</summary>
    /// <param name="hasFludd">Whether they have it.</param>
    public bool SetFludd(bool hasFludd) => Player(NetPlayerAction.Fludd, hasFludd ? 1 : 0);

    /// <summary>What the players may not do.</summary>
    /// <param name="rules">The rules, none for all of the game.</param>
    public bool Rules(NetRules rules) => Send(NetCommandType.Rules, null, [(int)rules]);

    /// <summary>A line of the board at the top right.</summary>
    /// <param name="row">Which, 0 to 7.</param>
    /// <param name="text">The text, empty to clear it.</param>
    /// <param name="color">Its colour.</param>
    public bool Board(int row, string text, Color color) => Send(NetCommandType.Board, text, [row, (int)color.Rgba]);

    /// <summary>Clears the board.</summary>
    public bool ClearBoard() => Send(NetCommandType.Board, "", [-1]);

    /// <summary>Hides parts of the HUD.</summary>
    /// <param name="parts">All that is hidden, none to show it all.</param>
    public bool HideHud(HudParts parts) => Send(NetCommandType.Hud, null, [(int)parts]);

    /// <summary>Marks a place of the world.</summary>
    /// <param name="marker">Which marker, 0 to 7.</param>
    /// <param name="position">The place.</param>
    /// <param name="text">What it says, empty for an arrow.</param>
    /// <param name="color">Its colour.</param>
    public bool Marker(int marker, Vector3 position, string text, Color color) =>
        Send(NetCommandType.Marker, text, [marker, -1, (int)color.Rgba, 0], [position.X, position.Y, position.Z]);

    /// <summary>Marks a player.</summary>
    /// <param name="marker">Which marker, 0 to 7.</param>
    /// <param name="slot">The slot of the player it is over.</param>
    /// <param name="text">What it says, empty for an arrow.</param>
    /// <param name="color">Its colour.</param>
    public bool Marker(int marker, int slot, string text, Color color) => Send(NetCommandType.Marker, text, [marker, slot, (int)color.Rgba, 0]);

    /// <summary>Takes a marker away.</summary>
    /// <param name="marker">Which, 0 to 7.</param>
    public bool RemoveMarker(int marker) => Send(NetCommandType.Marker, "", [marker, -1, 0, 1]);

    /// <summary>Fades the screen or flashes it.</summary>
    /// <param name="effect">What it does.</param>
    /// <param name="color">In which colour.</param>
    /// <param name="time">How long it takes.</param>
    public bool Screen(NetScreenEffect effect, Color color, TimeSpan time) =>
        Send(NetCommandType.Screen, null, [(int)effect, (int)color.Rgba], [(float)time.TotalSeconds]);

    /// <summary>Shakes the camera.</summary>
    /// <param name="strength">How hard: 1 is a hard hit.</param>
    /// <param name="time">How long.</param>
    public bool Shake(float strength, TimeSpan time) => Send(NetCommandType.Shake, null, [], [strength, (float)time.TotalSeconds]);

    /// <summary>Rumbles the controllers.</summary>
    /// <param name="hard">Hard, or weak.</param>
    /// <param name="times">How many times.</param>
    public bool Rumble(bool hard, int times = 1) => Send(NetCommandType.Rumble, null, [hard ? 1 : 0, times]);

    /// <summary>Shows a player splashed, as Shadow Mario is. For everyone: each game shows it on its own copy of that player.</summary>
    /// <param name="slot">The slot of who is splashed.</param>
    /// <param name="position">Where the water hits.</param>
    /// <param name="left">What is left in the meter over their head.</param>
    /// <param name="most">What a full meter has, 0 to show none.</param>
    /// <param name="options">How it is shown.</param>
    /// <param name="flush">How long their model is flushed, about 0.8 seconds when it is not said.</param>
    public bool Splash(int slot, Vector3 position, int left = 0, int most = 0, NetSplashOptions options = NetSplashOptions.None, TimeSpan flush = default) => Send(
        NetCommandType.Splash, null, [slot, left, most, (int)options], [position.X, position.Y, position.Z, (float)flush.TotalSeconds]);

    /// <summary>Keeps the players round a place.</summary>
    /// <param name="center">The place.</param>
    /// <param name="radius">How far from it they may go.</param>
    /// <param name="ring">Shows the edge.</param>
    /// <param name="color">The colour of the edge.</param>
    /// <param name="glide">How long the edge takes to get there from where it was.</param>
    public bool Bounds(Vector3 center, float radius, bool ring, Color color, TimeSpan glide = default) => Send(
        NetCommandType.Bounds, null, [ring ? (int)NetBoundsOptions.Ring : 0, (int)color.Rgba], [center.X, center.Y, center.Z, radius], [(float)glide.TotalSeconds]);

    /// <summary>Lets the players go anywhere again.</summary>
    public bool RemoveBounds() => Send(NetCommandType.Bounds, null);

    /// <summary>Paints goop on the stage's surfaces that have some. It goes to every player, at once.</summary>
    /// <param name="center">Where.</param>
    /// <param name="radius">How far round it.</param>
    /// <param name="tint">Which of its 64 tints, 0 for the stage's own.</param>
    /// <param name="options">Which surfaces.</param>
    public bool PaintGoop(Vector3 center, float radius, int tint = 0, NetGoopOptions options = NetGoopOptions.None) => Send(
        NetCommandType.Goop, null, [(int)NetGoopAction.Paint, tint, 0, (int)options], [center.X, center.Y, center.Z, radius]);

    /// <summary>Cleans goop. It goes to every player, at once.</summary>
    /// <param name="center">Where.</param>
    /// <param name="radius">How far round it.</param>
    /// <param name="options">Which surfaces.</param>
    public bool CleanGoop(Vector3 center, float radius, NetGoopOptions options = NetGoopOptions.None) => Send(
        NetCommandType.Goop, null, [(int)NetGoopAction.Clean, 0, 0, (int)options], [center.X, center.Y, center.Z, radius]);

    /// <summary>Changes the colour of a tint of goop.</summary>
    /// <param name="tint">Which, 0 to 63.</param>
    /// <param name="color">The colour; its alpha says how much of it, 0 for the goop's own.</param>
    public bool TintGoop(int tint, Color color) => Send(NetCommandType.Goop, null, [(int)NetGoopAction.Tint, tint, (int)color.Rgba]);

    private bool Object(ObjectFilter objects, NetObjectAction action, ReadOnlySpan<float> numbers, ReadOnlySpan<float> more = default) => Send(
        NetCommandType.Object, objects.Kind, [(int)objects.FirstType, (int)objects.LastType, objects.Index, (int)action], numbers, more);

    private bool Player(NetPlayerAction action, int value = 0, ReadOnlySpan<float> numbers = default) => Send(NetCommandType.Player, null, [(int)action, value], numbers);

    private bool Send(NetCommandType type, string? text, ReadOnlySpan<int> values = default, ReadOnlySpan<float> numbers = default, ReadOnlySpan<float> more = default)
    {
        var command = new SmsCmd { Size = (uint)sizeof(SmsCmd), Type = (uint)type, Flags = (uint)Options, DelayMs = Delay };
        values.CopyTo(new Span<int>(command.I, 4));
        numbers.CopyTo(new Span<float>(command.F, 4));
        more.CopyTo(new Span<float>(command.F2, 4));
        fixed (byte* bytes = NativeText.Bytes(text))
        {
            command.Text = bytes;
            return Table->Net->Send(_slots, &command) != 0;
        }
    }
}
