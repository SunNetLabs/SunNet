using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using SunNet.Engine;
using SunNet.Engine.Machine;
using SunNet.Engine.Symbols;
using SunNet.Generators;

namespace SunNet.Tests;

/// <summary>What is read of the game's own file is what the game does: its tables of functions are there to compare with.</summary>
[Collection("The one game")]
public sealed class GameSymbolsTests
{
    [Fact]
    public void EveryVirtualFunctionIsAtItsPlace()
    {
        Assert.SkipUnless(InstalledGame.IsThere, "The game is not installed.");
        using var image = new GameImage(InstalledGame.Path);
        ProgramModel program = DwarfReader.Read(image, signatures: false);
        Dictionary<string, uint> symbols = ReadSymbols(image);
        int compared = 0;
        var wrong = new List<string>();
        foreach (ClassModel type in program.Classes.Values)
        {
            if (Mangling.Find(type) is not { } name || !symbols.TryGetValue("_ZTV" + name, out uint table) || !symbols.TryGetValue("_ZTI" + name, out uint description))
            {
                continue;
            }

            // Where its virtual bases are comes before its description, and the functions after.
            while (image.ReadAddress(table) != description)
            {
                table += sizeof(long);
            }

            foreach (MethodModel method in type.Methods.Where(m => m.Slot >= 0 && symbols.ContainsKey(m.Symbol)))
            {
                compared++;
                if (image.ReadAddress(table + sizeof(long) + ((uint)method.Slot * sizeof(long))) != symbols[method.Symbol])
                {
                    wrong.Add($"{type.Name}::{method.Name}");
                }
            }
        }

        Assert.Empty(wrong);
        Assert.True(compared > 4000, $"Only {compared} functions were compared.");
    }

    [Fact]
    public void TheGeneratedClassesAreThoseOfTheGame()
    {
        Assert.SkipUnless(InstalledGame.IsThere, "The game is not installed.");

        // Nothing is called: any start will do for the addresses.
        GameProgram.Use(InstalledGame.Path, 0x400000);
        int classes = 0;
        var missing = new List<string>();
        foreach (Type type in typeof(GameClass).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(GameClass))))
        {
            var layout = (ClassLayout)type.GetInterfaceMap(typeof(IGameClass<>).MakeGenericType(type)).TargetMethods
                .Single(m => m.Name.EndsWith("get_LayoutOf", StringComparison.Ordinal)).Invoke(null, null)!;
            missing.AddRange(layout.FindMissing());
            classes++;
        }

        // Generate them again when the game has changed: dotnet run --project tools/SunNet.EngineBindings.
        Assert.Empty(missing);
        Assert.True(classes > 1500, $"Only {classes} classes were compared.");
    }

    [Fact]
    public unsafe void EveryFunctionOfTheHooksCanBeHooked()
    {
        Assert.SkipUnless(InstalledGame.IsThere, "The game is not installed.");

        // The game's code as it is in memory, with nothing that runs it.
        using var file = new PEReader(File.OpenRead(InstalledGame.Path));
        byte* memory = (byte*)NativeMemory.AlignedAlloc((nuint)file.PEHeaders.PEHeader!.SizeOfImage, 0x1000);
        foreach (SectionHeader section in file.PEHeaders.SectionHeaders.Where(s => s.SizeOfRawData > 0 && s.VirtualSize > 0))
        {
            PEMemoryBlock content = file.GetSectionData(section.VirtualAddress);
            Buffer.MemoryCopy(content.Pointer, memory + section.VirtualAddress, content.Length, content.Length);
        }

        GameProgram.Use(InstalledGame.Path, (nint)memory);
        using var image = new GameImage(InstalledGame.Path);
        uint[] starts = [.. image.ReadSymbols().Select(s => s.Value).Distinct().Order()];
        List<GameWay> ways = GameWay.ReadAll(typeof(GameClass).Assembly.GetCustomAttribute<GameTypesAttribute>()!.List);
        var wrong = new List<string>();
        int functions = 0;
        foreach (GameFunction function in typeof(GameClass).Assembly.GetTypes().Select(t => t.GetCustomAttribute<GameFunctionsAttribute>()).SelectMany(l => l is null ? [] : GameFunction.ReadAll(l.List, ways)))
        {
            functions++;
            nint at = GameProgram.Current.FindSymbol(function.Symbol);
            if (at == 0)
            {
                wrong.Add($"{function.Symbol} is not there");
                continue;
            }

            int place = Array.BinarySearch(starts, (uint)(at - (nint)memory));
            try
            {
                _ = HookWriter.Move(at, (nint)memory + (nint)starts[place + 1], function.Symbol);
            }
            catch (EngineException e)
            {
                wrong.Add(e.Message);
            }
        }

        NativeMemory.AlignedFree(memory);

        // A few small loops over matrices are the only ones: the mod is told as it is loaded.
        Assert.All(wrong, w => Assert.EndsWith("it goes back to its own start.", w, StringComparison.Ordinal));
        Assert.InRange(wrong.Count, 0, 5);
        Assert.True(functions > 12000, $"Only {functions} functions were tried.");
    }

    [Fact]
    public void WhatIsNoGameIsRefused()
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(file, new byte[0x2000]);
            Assert.Contains("not a 64-bit program of Windows", Assert.Throws<EngineException>(() => new GameImage(file)).Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static Dictionary<string, uint> ReadSymbols(GameImage image) =>
        image.ReadSymbols().DistinctBy(s => s.Key).ToDictionary(s => s.Key, s => s.Value, StringComparer.Ordinal);
}
