using SunNet.Native;

namespace SunNet.Host;

/// <summary>Starts .NET in the game, and hands the scripts to SunNet.Scripting there.</summary>
public sealed unsafe class HostMod : Mod
{
    // Static: .NET starts once, and goes on when the player switches the mod off.
    private static delegate* unmanaged<nint, nint, int> _load;
    private static delegate* unmanaged<void> _unload;

    /// <inheritdoc/>
    protected override void OnLoad()
    {
        if (_load is null)
        {
            Start(Folder);
        }

        if (_load((nint)NativeApi.Mod, (nint)NativeApi.Table) != 0)
        {
            throw new InvalidOperationException("The scripts cannot run: the lines above say why.");
        }
    }

    /// <inheritdoc/>
    protected override void OnUnload()
    {
        if (_unload is not null)
        {
            _unload();
        }
    }

    private static void Start(string folder)
    {
        Exception? failure = null;

        // Elsewhere: the game's thread has a stack of its own making, which .NET refuses to start on.
        var thread = new Thread(() =>
        {
            try
            {
                var runtime = new DotNetRuntime(Path.Combine(folder, "dotnet"), Path.Combine(folder, "scripting", "SunNet.Scripting"));
                _unload = (delegate* unmanaged<void>)runtime.GetFunction("SunNet.Scripting.Entry, SunNet.Scripting", "Unload");
                _load = (delegate* unmanaged<nint, nint, int>)runtime.GetFunction("SunNet.Scripting.Entry, SunNet.Scripting", "Load");
            }
            catch (Exception e)
            {
                failure = e;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException(".NET could not start in the game.", failure);
        }
    }
}
