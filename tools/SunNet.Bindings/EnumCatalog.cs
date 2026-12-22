namespace SunNet.Bindings;

/// <summary>Every enum of the library that comes from the header.</summary>
internal static class EnumCatalog
{
    public static IReadOnlyList<EnumSpec> All { get; } =
    [
        new("LogLevel", "How much a line of the log matters.", "SMS_LOG_"),
        new("EventId", "The events of the game, by their number.", "SMS_EV_", "uint"),
        new("GameMode", "What the game is showing.", "SMS_MODE_"),
        new("LeaveReason", "Why a stage was left.", "SMS_LEAVE_"),
        new("ItemKind", "What an item is.", "SMS_ITEM_"),
        new("NozzleChangeReason", "Why FLUDD changes nozzle.", "SMS_NOZZLE_"),
        new("DeathCause", "What cost Mario a life.", "SMS_DEATH_"),
        new("CubeSet", "The sets of trigger volumes of a stage.", "SMS_CUBE_"),
        new("Anchor", "A place of the canvas panels are stacked from.", "SMS_ANCHOR_"),
        new("OptionType", "What a setting of the Mods menu is.", "SMS_OPTION_"),
        new("NetRole", "This game's part in a multiplayer game.", "SMS_NET_", Members: ["SMS_NET_OFF", "SMS_NET_HOST", "SMS_NET_CLIENT"]),
        new("NetCharacter", "The character of a player.", "SMS_NET_CHAR_"),
        new("NetCommandType", "What a server mod has the players' games do.", "SMS_CMD_"),
        new("AreaKind", "What an area is.", "SMS_AREA_"),
        new("ActorEffect", "An effect of the game on an actor.", "SMS_EFFECT_"),
        new("ActorKind", "What a game object is.", "SMS_KIND_"),
        new("ModelFrame", "What a model of a mod is placed in.", "SMS_FRAME_"),
        new("BlendMode", "How textured triangles are drawn over what is behind them.", "SMS_BLEND_"),
        new("EventPriority", "The order of an event's handlers: lower runs first.", "SMS_PRIORITY_"),
        new("PadButtons", "The buttons of a controller.", "SMS_PAD_", "ushort", Flags: true),
        new("KeyModifiers", "The keys held with another.", "SMS_KEYMOD_", Flags: true),
        new("SpawnKind", "How a stage brings Mario in.", "SMS_START_"),
        new("MountKind", "What Mario rides.", "SMS_MOUNT_"),
        new("YoshiColor", "The colours of Yoshi.", "SMS_YOSHI_"),
        new("ActorType", "The bits of an actor type.", "SMS_ACTOR_", "uint", Flags: true),
        new("SaveFileAction", "What happened to a save file.", "SMS_SAVE_FILE_"),
        new("FileMenuItem", "The items of a save file's menu.", "SMS_FILE_MENU_", Extra: "    /// <summary>Closed without a choice.</summary>\n    None = -1,\n"),
        new("ShineTake", "How a Shine is taken.", "SMS_SHINE_TAKE_"),
        new("NozzleFireKind", "How FLUDD's trigger fires.", "SMS_FIRE_"),
        new("GameModel", "A model of the game an item may take.", "SMS_GAME_MODEL_"),
        new("YoshiEggKind", "Which egg of Yoshi's it is.", "SMS_EGG_"),
        new("TalkPhase", "Where a talk is.", "SMS_TALK_"),
        new("PauseKind", "What pauses the stage.", "SMS_PAUSE_"),
        new("TimerPhase", "What the timer of the HUD did.", "SMS_TIMER_", Members: ["SMS_TIMER_STARTED", "SMS_TIMER_STOPPED", "SMS_TIMER_OUT"]),
        new("SavePromptKind", "Why the game asks to save.", "SMS_SAVE_"),
        new("ModelColor", "A colour of an object's model.", "SMS_COLOR_"),
        new("PlayerParts", "Parts of Mario that may be left out.", "SMS_PLAYER_PART_", "uint", Flags: true),
        new("TextOptions", "How text is drawn.", "SMS_TEXT_", Flags: true),
        new("SystemSound", "Some of the game's system sounds.", "SMS_SOUND_", "uint"),
        new("Music", "Some of the game's music.", "SMS_MUSIC_", "uint"),
        new("NetPlayerStates", "What a player of a multiplayer game is doing.", "SMS_NETP_", "uint", Flags: true),
        new("NetCommandOptions", "How a command is sent.", "SMS_CMD_", "uint", Flags: true, Members: ["SMS_CMD_STICKY", "SMS_CMD_UNSTICK"]),
        new("NetTimerMode", "What the clock of the HUD shows.", "SMS_TIMER_", Members: ["SMS_TIMER_HIDE", "SMS_TIMER_SHOW", "SMS_TIMER_UP", "SMS_TIMER_DOWN"]),
        new("NetActorsAction", "What becomes of the actors of a stage.", "SMS_ACTORS_"),
        new("NetObjectAction", "What becomes of an object of a stage.", "SMS_OBJECT_"),
        new("NetPlayerAction", "What becomes of a player.", "SMS_PLAYER_"),
        new("NetRules", "What players may not do, or may do to each other.", "SMS_RULE_", "uint", Flags: true),
        new("NetGoopAction", "What becomes of a stage's goop.", "SMS_GOOP_", Members: ["SMS_GOOP_PAINT", "SMS_GOOP_CLEAN", "SMS_GOOP_TINT"]),
        new("NetGoopOptions", "Where goop is painted.", "SMS_GOOP_", "uint", Flags: true, Members: ["SMS_GOOP_AT_HEIGHT"]),
        new("NetBoundsOptions", "How the edge of an arena shows.", "SMS_BOUNDS_", "uint", Flags: true),
        new("NetSplashOptions", "How a splashed player shows it.", "SMS_SPLASH_", "uint", Flags: true),
        new("HudParts", "The parts of the game's HUD.", "SMS_HUD_", "uint", Flags: true),
        new("NetScreenEffect", "An effect on the whole screen.", "SMS_SCREEN_"),
        new("NetRespawnKind", "Where a player comes back.", "SMS_RESPAWN_"),
        new("HeldFluddPose", "How FLUDD is held.", "SMS_POSE_", Flags: true),
        new("ActorStates", "The state of an actor.", "SMS_ACTOR_FLAG_", "uint", Flags: true),
        new("ZoomOptions", "How a zoom is asked for.", "SMS_ZOOM_", Flags: true),
    ];

    /// <summary>The numbers that are no enum's: the library names them where it uses them.</summary>
    public static IReadOnlySet<string> Constants { get; } = new HashSet<string>
    {
        "SMS_MOD_API_MAJOR", "SMS_MOD_API_MINOR", "SMS_MOD_API_PRERELEASE", "SMS_CONTINUE", "SMS_CANCEL", "SMS_EPISODE_SELECT",
        "SMS_NET_MAX_PLAYERS", "SMS_NET_ALL", "SMS_GOOP_TINTS", "SMS_FILES_MOD", "SMS_FILES_CURRENT", "SMS_HELD_FLUDD_MAGIC",
        "SMS_PARTS_MAGIC", "SMS_PARTS_MARIO", "SMS_PARTS_YOSHI", "SMS_PARTS_FLUDD", "SMS_LEVELS_MAGIC", "SMS_BODIES_MAGIC",
    };

    /// <summary>The constants of each enum. Every number of the header goes to one enum, or is one of <see cref="Constants"/>.</summary>
    public static IReadOnlyDictionary<EnumSpec, List<CConstant>> Assign(HeaderModel model)
    {
        var assigned = All.ToDictionary(s => s, _ => new List<CConstant>());
        foreach (CConstant constant in model.Constants.Values.Where(c => !Constants.Contains(c.Name)))
        {
            EnumSpec spec = All.FirstOrDefault(s => s.Members?.Contains(constant.Name) == true)
                ?? All.Where(s => s.Members is null && constant.Name.StartsWith(s.Prefix, StringComparison.Ordinal)).MaxBy(s => s.Prefix.Length)
                ?? throw new BindingException($"{constant.Name} belongs to no enum: add it to {nameof(EnumCatalog)}");
            assigned[spec].Add(constant);
        }

        return assigned;
    }
}
