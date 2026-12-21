using System.Collections.Concurrent;
using SunNet.Native;

namespace SunNet;

/// <summary>The thread the game runs on, the only one that may use it. What follows an await in a handler comes back to it.</summary>
public static class GameThread
{
    private static readonly ConcurrentQueue<Action> Waiting = new();
    private static readonly GameSynchronizationContext Context = new();

    /// <summary>This is the game's thread.</summary>
    public static bool IsCurrent => NativeApi.IsGameThread;

    /// <summary>Runs something on the game's thread, at the top of its next frame. May be used from any thread.</summary>
    /// <param name="action">What to run.</param>
    public static void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Waiting.Enqueue(action);
    }

    internal static void Enter()
    {
        // Another mod's runtime may have set its own since the last call.
        if (SynchronizationContext.Current != Context)
        {
            SynchronizationContext.SetSynchronizationContext(Context);
        }
    }

    internal static void RunWaiting()
    {
        // What these add waits for the next frame, so that a loop of awaits never holds the game.
        for (int count = Waiting.Count; count > 0 && Waiting.TryDequeue(out Action? action); count--)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Error("Something posted to the game's thread failed", e);
            }
        }
    }
}
