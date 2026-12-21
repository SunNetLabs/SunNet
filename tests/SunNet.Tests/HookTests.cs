using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Engine;
using SunNet.Engine.Machine;

namespace SunNet.Tests;

/// <summary>Hooks of functions written here in the processor's own code: nothing of the game is needed. The tests of one class run one after the other.</summary>
[Collection("The one game")]
public sealed unsafe class HookTests : IDisposable
{
    private static readonly List<string> Calls = [];
    private static NativeHook? _first;
    private static NativeHook? _second;

    public HookTests()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64, "The hooks are those of the game for Windows.");
        _ = FakeGame.Load(new TestMod());
        Calls.Clear();
    }

    public void Dispose()
    {
        _first?.Remove();
        _second?.Remove();
        _first = _second = null;
    }

    /// <summary>Starts of functions, each in a way that has to be changed when it is moved.</summary>
    [Theory]
    [InlineData("8D 41 01 C3 CC CC CC CC", 4, 5)] // lea eax, [rcx + 1]; ret: smaller than the jump
    [InlineData("85 C9 74 06 B8 01 00 00 00 C3 B8 02 00 00 00 C3", 0, 2)] // test ecx, ecx; jz short
    [InlineData("85 C9 74 06 B8 01 00 00 00 C3 B8 02 00 00 00 C3", 4, 1)]
    [InlineData("8B 05 02 00 00 00 C3 CC 2A 00 00 00", 0, 42)] // mov eax, [rip + 2]
    [InlineData("EB 03 CC CC CC 8D 41 07 C3", 1, 8)] // jmp short
    [InlineData("E9 02 00 00 00 CC CC 8D 41 07 C3", 1, 8)] // jmp
    [InlineData("48 83 EC 28 E8 07 00 00 00 48 83 C4 28 FF C0 C3 8D 41 09 C3", 1, 11)] // sub rsp, 40; call
    [InlineData("31 C0 FF C0 FF C9 75 F8 C3", 1, 1)] // a loop to the very start: it goes through the hook, and xor eax, eax
    public void AFunctionKeepsItsWork(string code, int given, int expected)
    {
        nint function = Place(code);
        var call = (delegate* unmanaged<int, int>)function;
        Assert.Equal(expected, call(given));
        _first = Hook(function, (nint)(delegate* unmanaged<int, int>)&AddHundred, 1, HookResult.Integer);
        Assert.Equal(expected, call(given));
        _first.IsOn = true;
        Assert.Equal(expected + 100, call(given));
        _first.IsOn = false;
        Assert.Equal(expected, call(given));
    }

    [Fact]
    public void AFunctionThatGoesBackIntoItsStartIsRefused()
    {
        // xor eax, eax; again: inc eax; dec ecx; jnz again; ret
        nint function = Place("31 C0 FF C0 FF C9 75 FA C3");
        Assert.Contains("goes back to its own start", Assert.Throws<EngineException>(() => Hook(function, 1, 1, HookResult.Integer)).Message, StringComparison.Ordinal);
        Assert.Equal(3, ((delegate* unmanaged<int, int>)function)(3));
    }

    [Fact]
    public void ParametersOnTheStackAreGiven()
    {
        // The sum of seven.
        var call = (delegate* unmanaged<int, int, int, int, int, int, int, int>)Place("89 C8 01 D0 44 01 C0 44 01 C8 03 44 24 28 03 44 24 30 03 44 24 38 C3");
        _first = Hook((nint)call, (nint)(delegate* unmanaged<int, int, int, int, int, int, int, int>)&OfSeven, 7, HookResult.Integer);
        Assert.Equal(1234567, call(1000000, 200000, 30000, 4000, 500, 60, 7));
        _first.IsOn = true;
        Assert.Equal(-1234567, call(1000000, 200000, 30000, 4000, 500, 60, 7));
        Assert.Equal(["1000000 200000 30000 4000 500 60 7"], Calls);
    }

    [Fact]
    public void FloatsAreGiven()
    {
        // addss xmm0, xmm1; ret
        var call = (delegate* unmanaged<float, float, float>)Place("F3 0F 58 C1 C3");
        _first = Hook((nint)call, (nint)(delegate* unmanaged<float, float, float>)&TenTimes, 2, HookResult.Float);
        _first.IsOn = true;
        Assert.Equal(37.5f, call(1.25f, 2.5f));
    }

    /// <summary>The game's compiler has callers count on registers that a function leaves alone, past what the platform asks.</summary>
    [Theory]
    [InlineData(HookResult.None)]
    [InlineData(HookResult.Integer)]
    [InlineData(HookResult.Float)]
    public void TheOtherRegistersAreGivenBack(HookResult result)
    {
        // Puts all the registers a function may change, calls it, and says what they are then.
        var call = (delegate* unmanaged<ulong*, ulong*, nint, void>)Place(
            "53 56 57 48 83 EC 20 48 89 CE 48 89 D3 4C 89 C7 " +
            "0F 10 46 40 0F 10 4E 50 0F 10 56 60 0F 10 5E 70 0F 10 A6 80 00 00 00 0F 10 AE 90 00 00 00 " +
            "48 8B 06 48 8B 4E 08 48 8B 56 10 4C 8B 46 18 4C 8B 4E 20 4C 8B 56 28 4C 8B 5E 30 FF D7 " +
            "48 89 03 48 89 4B 08 48 89 53 10 4C 89 43 18 4C 89 4B 20 4C 89 53 28 4C 89 5B 30 " +
            "0F 11 43 40 0F 11 4B 50 0F 11 53 60 0F 11 5B 70 0F 11 A3 80 00 00 00 0F 11 AB 90 00 00 00 " +
            "48 83 C4 20 5F 5E 5B C3");
        nint function = Place("C3 CC CC CC CC CC CC CC");
        nint replacement = result switch
        {
            HookResult.Integer => (nint)(delegate* unmanaged<int>)&Seven,
            HookResult.Float => (nint)(delegate* unmanaged<float>)&Half,
            _ => (nint)(delegate* unmanaged<void>)&Trash,
        };
        _first = Hook(function, replacement, 0, result);
        ulong* given = stackalloc ulong[20], got = stackalloc ulong[20];
        for (int i = 0; i < 20; i++)
        {
            given[i] = 0x1111111111111111 * (ulong)((i % 15) + 1);
        }

        foreach (bool isOn in new[] { false, true })
        {
            _first.IsOn = isOn;
            call(given, got, function);
            for (int i = 0; i < 20; i++)
            {
                if (isOn && i == 0 && result == HookResult.Integer)
                {
                    Assert.Equal(7, (int)got[i]);
                }
                else if (isOn && i is 8 or 9 && result == HookResult.Float)
                {
                    Assert.True(i == 9 || BitConverter.UInt32BitsToSingle((uint)got[i]) == 0.5f);
                }
                else
                {
                    // The eighth is of no register: it keeps the next ones where a register of 16 bytes may be.
                    Assert.True(i == 7 || got[i] == given[i], $"Register {i} is {got[i]:X}");
                }
            }
        }
    }

    [Fact]
    public void TheLastThatCameIsCalledFirst()
    {
        var call = (delegate* unmanaged<int, int>)Place("8D 41 01 C3 CC CC CC CC");
        _first = Hook((nint)call, (nint)(delegate* unmanaged<int, int>)&AddHundred, 1, HookResult.Integer);
        _second = Hook((nint)call, (nint)(delegate* unmanaged<int, int>)&Twice, 1, HookResult.Integer);
        _first.IsOn = _second.IsOn = true;
        Assert.Equal((4 + 1 + 100) * 2, call(4));

        // Either may go, and the other stays.
        _first.Remove();
        Assert.False(_first.IsOn);
        Assert.Equal((4 + 1) * 2, call(4));
        _ = Assert.Throws<InvalidOperationException>(() => _first.IsOn = true);
        nint original = _first.Original;

        // Saved again, it has its turn again, and takes no more memory.
        _first = Hook((nint)call, (nint)(delegate* unmanaged<int, int>)&AddHundred, 1, HookResult.Integer);
        _first.IsOn = true;
        Assert.Equal(original, _first.Original);
        Assert.Equal((4 + 1 + 100) * 2, call(4));
        _second.Remove();
        Assert.Equal(4 + 1 + 100, call(4));
        _first.Remove();
        Assert.Equal(4 + 1, call(4));
    }

    private static NativeHook Hook(nint function, nint replacement, int parameters, HookResult result) =>
        NativeHook.Install(function, function + 32, replacement, parameters, result, "It");

    private static nint Place(string code)
    {
        byte[] bytes = Convert.FromHexString(code.Replace(" ", "", StringComparison.Ordinal));
        (nint at, _) = CodeMemory.Take((nint)NativeLibrary.GetMainProgramHandle(), bytes.Length + 32, 0);
        CodeMemory.Write(at, [.. bytes, .. Enumerable.Repeat((byte)0xCC, 32)]);
        return at;
    }

    [UnmanagedCallersOnly]
    private static int AddHundred(int value) => ((delegate* unmanaged<int, int>)_first!.Original)(value) + 100;

    [UnmanagedCallersOnly]
    private static int Twice(int value) => ((delegate* unmanaged<int, int>)_second!.Original)(value) * 2;

    [UnmanagedCallersOnly]
    private static int OfSeven(int a, int b, int c, int d, int e, int f, int g)
    {
        Calls.Add($"{a} {b} {c} {d} {e} {f} {g}");
        return -((delegate* unmanaged<int, int, int, int, int, int, int, int>)_first!.Original)(a, b, c, d, e, f, g);
    }

    [UnmanagedCallersOnly]
    private static float TenTimes(float a, float b) => ((delegate* unmanaged<float, float, float>)_first!.Original)(a, b) * 10;

    [UnmanagedCallersOnly]
    private static int Seven() => 7;

    [UnmanagedCallersOnly]
    private static float Half() => 0.5f;

    [UnmanagedCallersOnly]
    private static void Trash() => Calls.Add(new string('a', 40) + Environment.TickCount64 * 1.5);
}
