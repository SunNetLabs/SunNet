using System.Diagnostics;

namespace SunNet.Scripting;

/// <summary>A script mod: compiled as it starts, and again each time one of its files is saved.</summary>
/// <param name="id">Its id.</param>
/// <param name="folder">Its folder.</param>
/// <param name="cache">Where compiled scripts are kept.</param>
/// <param name="handle">Its SmsMod.</param>
/// <param name="api">The game's SmsApi.</param>
/// <param name="log">Writes to the log under its id, from any thread.</param>
internal sealed class Script(string id, string folder, string cache, nint handle, nint api, Action<LogLevel, string> log)
{
    private static readonly TimeSpan Look = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _stop = new();
    private ScriptVersion? _running;

    /// <summary>Its id.</summary>
    public string Id { get; } = id;

    /// <summary>What is wrong with its files now. The version before the errors goes on running.</summary>
    public IReadOnlyList<string> Errors { get; private set; } = [];

    /// <summary>When it was last loaded again, by <see cref="Stopwatch.GetTimestamp"/>. 0 when it was not.</summary>
    public long Reloaded { get; private set; }

    /// <summary>Compiles it and runs it.</summary>
    public void Start()
    {
        string seen = ScriptSources.Stamp(folder);

        // Elsewhere: the compiler goes deep, and the game's stack is small.
        Swap(Task.Run(Build).GetAwaiter().GetResult());
        _ = Task.Run(() => Watch(seen));
    }

    /// <summary>Stops it.</summary>
    public void Stop()
    {
        _stop.Cancel();
        _running?.Unload();
        _running = null;
    }

    private BuiltScript Build()
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            return new BuiltScript(ScriptVersion.Open(Id, ScriptCompiler.Compile(Id, folder, cache, w => log(LogLevel.Warn, w))), [], Stopwatch.GetElapsedTime(start));
        }
        catch (ScriptException e)
        {
            return new BuiltScript(null, e.Errors, Stopwatch.GetElapsedTime(start));
        }
        catch (Exception e)
        {
            log(LogLevel.Error, $"The script could not be compiled: {e}");
            return new BuiltScript(null, [e.Message], Stopwatch.GetElapsedTime(start));
        }
    }

    /// <summary>On the game's thread, between two frames.</summary>
    private void Swap(BuiltScript built)
    {
        Errors = built.Errors;
        foreach (string error in built.Errors)
        {
            log(LogLevel.Error, error);
        }

        if (built.Version is null)
        {
            if (_running is not null)
            {
                log(LogLevel.Warn, "The version before these errors goes on.");
            }

            return;
        }

        bool again = _running is not null;
        _running?.Unload();
        _running = built.Version;
        if (!_running.Load(handle, api))
        {
            Errors = ["It failed as it was loaded: the game's log says why."];
        }
        else
        {
            Reloaded = again ? Stopwatch.GetTimestamp() : 0;
            log(LogLevel.Info, $"{(again ? "Loaded again" : "Loaded")}, ready in {built.Time.TotalMilliseconds:0} ms");
        }
    }

    private async Task Watch(string seen)
    {
        try
        {
            while (true)
            {
                await Task.Delay(Look, _stop.Token);
                string now = ScriptSources.Stamp(folder);
                if (now == seen)
                {
                    continue;
                }

                // Editors save in several steps, and several files at once.
                for (string before = seen; now != before; now = ScriptSources.Stamp(folder))
                {
                    before = now;
                    await Task.Delay(Settle, _stop.Token);
                }

                seen = now;
                BuiltScript built = Build();
                GameThread.Post(() =>
                {
                    if (!_stop.IsCancellationRequested)
                    {
                        Swap(built);
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            log(LogLevel.Error, $"The script is not watched any more: {e}");
        }
    }
}
