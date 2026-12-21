using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;

namespace SunNet.GameRunner;

/// <summary>Runs the game on a desktop no one looks at, so that its window neither shows nor takes the keyboard.</summary>
internal static unsafe partial class HiddenGame
{
    private const string Desktop = "sunnet-game-runner";

    /// <summary>Runs the game, stopping it when its time is up. Returns its exit code, or null when it was stopped.</summary>
    public static uint? Run(string game, string log, IReadOnlyDictionary<string, string> environment, TimeSpan time)
    {
        // The game takes its environment from this process.
        foreach ((string name, string value) in environment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }

        nint desktop = Check(CreateDesktop(Desktop, 0, 0, 0, 0x10000000 /* GENERIC_ALL */, 0));

        // A pipe, not the file itself: the game writes from several threads, whose lines would overwrite each other there.
        using var output = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
        nint handle = output.ClientSafePipeHandle.DangerousGetHandle();
        fixed (char* name = Desktop)
        {
            var startup = new StartupInfo { Size = sizeof(StartupInfo), Desktop = name, Flags = 0x100 /* STARTF_USESTDHANDLES */, Output = handle, Error = handle };
            _ = Check(CreateProcess(game, 0, 0, 0, 1, 0x08000000 /* CREATE_NO_WINDOW */, 0, null, &startup, out ProcessInformation process));
            output.DisposeLocalCopyOfClientHandle();
            Task copy = Task.Run(() =>
            {
                using FileStream file = File.Create(log);
                output.CopyTo(file);
            });
            try
            {
                if (WaitForSingleObject(process.Process, (uint)time.TotalMilliseconds) != 0)
                {
                    _ = TerminateProcess(process.Process, 0);
                    _ = WaitForSingleObject(process.Process, 5000);
                    return null;
                }

                _ = Check(GetExitCodeProcess(process.Process, out uint code));
                return code;
            }
            finally
            {
                copy.Wait();
                _ = CloseHandle(process.Thread);
                _ = CloseHandle(process.Process);
                _ = CloseDesktop(desktop);
            }
        }
    }

    private static nint Check(nint result) => result != 0 ? result : throw new Win32Exception(Marshal.GetLastPInvokeError());

    [LibraryImport("user32", EntryPoint = "CreateDesktopW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateDesktop(string name, nint device, nint mode, uint flags, uint access, nint security);

    [LibraryImport("user32")]
    private static partial int CloseDesktop(nint desktop);

    [LibraryImport("kernel32", EntryPoint = "CreateProcessW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CreateProcess(string application, nint commandLine, nint processSecurity, nint threadSecurity, int inherit, uint flags, nint environment, string? directory, StartupInfo* startup, out ProcessInformation process);

    [LibraryImport("kernel32")]
    private static partial uint WaitForSingleObject(nint handle, uint milliseconds);

    [LibraryImport("kernel32")]
    private static partial int TerminateProcess(nint process, uint code);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial int GetExitCodeProcess(nint process, out uint code);

    [LibraryImport("kernel32")]
    private static partial int CloseHandle(nint handle);
}
