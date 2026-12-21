using SunNet.Native;

namespace SunNet;

/// <summary>Writes to the game's log, under the mod's id. May be used from any thread.</summary>
public static class Log
{
    /// <summary>A detail, shown only when the game runs with SMS_NATIVE_MODS_DEBUG=1.</summary>
    public static void Debug(string message) => NativeApi.Log(LogLevel.Debug, message);

    /// <summary>What the mod does.</summary>
    public static void Info(string message) => NativeApi.Log(LogLevel.Info, message);

    /// <summary>Something is wrong, but the mod goes on.</summary>
    public static void Warn(string message) => NativeApi.Log(LogLevel.Warn, message);

    /// <summary>Something failed.</summary>
    public static void Error(string message) => NativeApi.Log(LogLevel.Error, message);

    /// <summary>Something failed, with the exception that says why.</summary>
    public static void Error(string message, Exception exception) => Error($"{message}: {exception}");
}
