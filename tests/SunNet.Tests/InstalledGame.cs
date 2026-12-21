namespace SunNet.Tests;

/// <summary>The game the launcher built on this machine. The tests that read it are skipped where there is none.</summary>
internal static class InstalledGame
{
    public static string Path { get; } = Environment.GetEnvironmentVariable("SUNNET_GAME") ?? System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "sms-launcher", "sms-pc-port", "build", "windows-64", "sms.exe");

    public static bool IsThere => File.Exists(Path);
}
