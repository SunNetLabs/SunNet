using SunNet.GameRunner;

if (args.Length == 0)
{
    Console.Error.WriteLine("""
        usage: SunNet.GameRunner <mod folder>... [--seconds 40] [--stage 1,1] [--shots 600,900] [--press a@1400+10,stick_up@1500+60] [--edit "20 my-script/main.cs new.cs"] [--expect "text of the log"] [--out artifacts/game]
        SUNNET_DISC_IMAGE names the disc image of the game; SUNNET_GAME its sms.exe, the launcher's by default.
        --edit puts a file in place of a mod's while the game runs, after so many seconds: a script is loaded again. It may come several times.
        """);
    return 2;
}

var mods = new List<string>();
var edits = new List<(int Seconds, string Target, string Source)>();
int seconds = 40;
string stage = "1,1", shots = "", presses = "", expected = "", output = Path.Combine("artifacts", "game");
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seconds": seconds = int.Parse(args[++i]); break;
        case "--stage": stage = args[++i]; break;
        case "--shots": shots = args[++i]; break;
        case "--press": presses = args[++i]; break;
        case "--edit":
            string[] edit = args[++i].Split(' ', 3);
            edits.Add((int.Parse(edit[0]), edit[1], Path.GetFullPath(edit[2])));
            break;
        case "--expect": expected = args[++i]; break;
        case "--out": output = args[++i]; break;
        default: mods.Add(args[i]); break;
    }
}

string game = Environment.GetEnvironmentVariable("SUNNET_GAME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "sms-launcher", "sms-pc-port", "build", "windows-64", "sms.exe");
string? disc = Environment.GetEnvironmentVariable("SUNNET_DISC_IMAGE");
foreach ((string what, string? path) in new[] { ("SUNNET_GAME", game), ("SUNNET_DISC_IMAGE", disc) })
{
    if (!File.Exists(path))
    {
        Console.Error.WriteLine($"{what} is not a file: {path ?? "not set"}");
        return 2;
    }
}

output = Path.GetFullPath(output);
string Folder(string name) => Directory.CreateDirectory(Path.Combine(output, name)).FullName;
string modsFolder = Folder("mods");
Directory.Delete(modsFolder, true);
foreach (string mod in mods)
{
    string source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(mod));
    foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
    {
        string target = Path.Combine(modsFolder, Path.GetFileName(source), Path.GetRelativePath(source, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
    }
}

// Everything the game writes goes to the output folder: the player's saves and settings are not touched.
var environment = new Dictionary<string, string>
{
    ["SDL_AUDIODRIVER"] = "dummy",
    ["SMS_DISC_IMAGE"] = disc!,
    ["SMS_NATIVE_MODS_DIR"] = modsFolder,
    ["SMS_NATIVE_MODS_DATA"] = Folder("data"),
    ["SMS_SAVE_DIR"] = Folder("save"),
    ["SMS_SAVE_STATE_DIR"] = Folder("states"),
    ["SMS_SETTINGS"] = Path.Combine(output, "settings.ini"),
    ["SMS_SETTINGS_SAVE"] = Path.Combine(output, "settings.ini"),
    ["SMS_GX_SHADER_CACHE"] = Path.Combine(output, "shaders.bin"),
    ["SMS_TEXTURE_PACK_CACHE"] = Folder("textures"),
    ["SMS_WARP"] = stage,
    ["SMS_WARP_DIRECT"] = "1",
    ["SMS_WINDOW_SIZE"] = "960x720",
};
if (shots.Length > 0)
{
    environment["SMS_WINDOW_SHOTS"] = shots;
    environment["SMS_SHOT_DIR"] = Folder("shots");
}

if (presses.Length > 0)
{
    environment["SMS_AUTOPRESS"] = presses;
}

string log = Path.Combine(output, "game.log");
foreach ((int after, string target, string source) in edits)
{
    _ = Task.Delay(TimeSpan.FromSeconds(after)).ContinueWith(_ => File.WriteAllBytes(Path.Combine(modsFolder, target), File.ReadAllBytes(source)), TaskScheduler.Default);
}

uint? ended = HiddenGame.Run(game, log, environment, TimeSpan.FromSeconds(seconds));
string[] lines = File.ReadAllLines(log);
foreach (string line in lines.Where(l => mods.Any(m => l.Contains(Path.GetFileName(Path.TrimEndingDirectorySeparator(m)), StringComparison.Ordinal))))
{
    Console.WriteLine(line);
}

bool missing = expected.Length > 0 && !lines.Any(l => l.Contains(expected, StringComparison.Ordinal));
if (missing)
{
    Console.WriteLine($"The log does not have: {expected}");
}

Console.WriteLine(ended is null ? $"The game ran for {seconds} s and was stopped." : $"The game ended by itself with 0x{ended:X8}.");
Console.WriteLine($"Log: {log}");
return missing || ended is not null ? 1 : 0;
