using System.Collections.Concurrent;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>Finds the functions the compiler wrote out again inside of those that call them: a hook does not run there.</summary>
internal sealed class CopyFinder(UnitReader unit, ConcurrentDictionary<string, ConcurrentDictionary<string, bool>> found)
{
    private readonly Dictionary<long, string?> _symbols = [];

    /// <summary>For each function, by its name for the linker, those that have a copy of it.</summary>
    public static IReadOnlyDictionary<string, ConcurrentDictionary<string, bool>> Find(GameImage image)
    {
        var found = new ConcurrentDictionary<string, ConcurrentDictionary<string, bool>>(StringComparer.Ordinal);
        _ = Parallel.ForEach(UnitReader.FindUnits(image), offset =>
        {
            var unit = new UnitReader(image, offset);
            unit.Read(unit.First, out Die first);
            if (first.Tag == DieTag.CompileUnit && first.HasChildren)
            {
                new CopyFinder(unit, found).Read(first.Next, null);
            }
        });
        return found;
    }

    private void Read(long at, string? caller)
    {
        while (true)
        {
            unit.Read(at, out Die die);
            if (die.Tag == DieTag.None)
            {
                return;
            }

            if (die.Tag == DieTag.InlinedSubroutine && caller is not null && SymbolOf(die.Origin) is { } copied && copied != caller)
            {
                found.GetOrAdd(copied, _ => new ConcurrentDictionary<string, bool>(StringComparer.Ordinal))[caller] = true;
            }

            // The body of a function, and the namespaces and blocks one may be in. What a class holds has no code.
            if (die.HasChildren && (caller is not null || die.Tag == DieTag.Namespace || (die.Tag == DieTag.Subprogram && die.HasCode)))
            {
                Read(die.Next, die.Tag == DieTag.Subprogram ? SymbolOf(die.Offset) ?? caller : caller);
            }

            at = unit.Skip(die);
        }
    }

    private unsafe string? SymbolOf(long offset)
    {
        if (offset == 0)
        {
            return null;
        }

        if (!_symbols.TryGetValue(offset, out string? symbol))
        {
            unit.Read(offset, out Die die);
            symbol = UnitReader.Text(die.Symbol) ?? SymbolOf(die.Origin != 0 ? die.Origin : die.Specification);
            _symbols[offset] = symbol;
        }

        return symbol;
    }
}
