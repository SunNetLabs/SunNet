using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Native;

namespace SunNet.Scripting;

/// <summary>Runs the mods whose mod.ini says "runtime = csharp", and shows their errors over the game.</summary>
internal sealed unsafe class ScriptingMod : Mod
{
    private const float LineHeight = 14;
    private const int MostLines = 8;
    private static readonly TimeSpan NoticeTime = TimeSpan.FromSeconds(2);

    private static readonly Dictionary<nint, Script> Scripts = [];
    private static string _cache = "";

    protected internal override void OnLoad()
    {
        _cache = Path.Combine(DataFolder, "compiled");
        fixed (byte* runtime = "csharp\0"u8)
        {
            if (NativeApi.Table->Core->HostRuntime(NativeApi.Mod, runtime, &Start, &Stop, null) == 0)
            {
                throw new InvalidOperationException("Another mod runs the scripts in C#.");
            }
        }

        Events.Draw += _ => OnDraw();
        Log.Info($"C# scripts run on .NET {Environment.Version}");
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Start(SmsMod* host, SmsMod* script, void* user)
    {
        try
        {
            string id = NativeText.Read(NativeApi.Table->Core->ModId(script)) ?? "";
            string folder = Path.GetFullPath(NativeText.Read(NativeApi.Table->Core->ModDir(script)) ?? "");
            var handle = (nint)script;
            Scripts[handle] = new Script(id, folder, _cache, handle, (nint)NativeApi.Table, (level, text) => NativeApi.Log((SmsMod*)handle, level, text));
            Scripts[handle].Start();
        }
        catch (Exception e)
        {
            Log.Error("A script could not be started", e);
        }

        // Even with errors in it: the game would not start it again once they are corrected.
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Stop(SmsMod* host, SmsMod* script, void* user)
    {
        try
        {
            if (Scripts.Remove((nint)script, out Script? running))
            {
                running.Stop();
            }
        }
        catch (Exception e)
        {
            Log.Error("A script could not be stopped", e);
        }
    }

    private static void OnDraw()
    {
        var lines = new List<(string Text, Color Color)>();
        foreach (Script script in Scripts.Values)
        {
            if (script.Errors.Count > 0)
            {
                lines.Add(($"{script.Id}: {script.Errors.Count} error{(script.Errors.Count > 1 ? "s" : "")}", Color.Yellow));
                lines.AddRange(script.Errors.Select(e => (e, Color.White)));
            }
            else if (script.Reloaded != 0 && Stopwatch.GetElapsedTime(script.Reloaded) < NoticeTime)
            {
                lines.Add(($"{script.Id} loaded again", Color.Green));
            }
        }

        if (lines.Count == 0)
        {
            return;
        }

        if (lines.Count > MostLines)
        {
            lines.RemoveRange(MostLines - 1, lines.Count - MostLines + 1);
            lines.Add(("The game's log has the rest.", Color.Gray));
        }

        float most = Draw.CanvasSize.X - 40;
        float width = Math.Min(lines.Max(l => Draw.MeasureText(l.Text, LineHeight)) + 16, most);
        var panel = new Rect((Draw.CanvasSize.X - width) / 2, 20, width, (lines.Count * LineHeight) + 12);
        Draw.Rect(panel, Color.Black.WithAlpha(200));
        using (Draw.Clip(panel))
        {
            for (int i = 0; i < lines.Count; i++)
            {
                Draw.Text(lines[i].Text, new Vector2(panel.X + 8, panel.Y + 6 + (i * LineHeight)), LineHeight, lines[i].Color);
            }
        }
    }
}
