using System.Collections;
using SunNet.Engine.Symbols;

namespace SunNet.Engine;

/// <summary>What a list of the game holds. Each time it is gone through, it is as it was when that began: the game may change it meanwhile.</summary>
/// <typeparam name="T">The class of what it holds.</typeparam>
public sealed unsafe class GameItems<T> : IReadOnlyCollection<T>
    where T : GameClass, IGameClass<T>
{
    // A list that turns in circles is no list any more.
    private const int Most = 100_000;

    // A node of a list: the next one, the one before, and what it holds.
    private const int NodeSize = 3;

    private readonly GameClass _list;

    internal GameItems(GameClass list) => _list = list;

    /// <summary>How many there are now.</summary>
    public int Count => Read().Count;

    /// <summary>Puts one at the end.</summary>
    /// <param name="item">What to put.</param>
    /// <exception cref="NotSupportedException">The list is not one of nodes, as those of the scene are.</exception>
    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        nint* end = FindRing();
        nint* node = (nint*)GameMemory.Allocate(NodeSize * sizeof(nint));
        node[0] = (nint)end;
        node[1] = end[1];
        node[2] = item.Check();
        *(nint**)end[1] = node;
        end[1] = (nint)node;
        ++*FindSize();
    }

    /// <summary>Takes one out. The object stays: nothing is destroyed.</summary>
    /// <param name="item">What to take out.</param>
    /// <returns>It was in the list.</returns>
    /// <exception cref="NotSupportedException">The list is not one of nodes, as those of the scene are.</exception>
    public bool Remove(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        nint* end = FindRing();
        int left = Most;
        for (nint* node = (nint*)*end; node != end && node is not null && left > 0; node = (nint*)*node, left--)
        {
            if (node[2] == item.Pointer)
            {
                // The node itself stays in memory, and leads on: the game may be going through the list. It goes with the stage.
                *(nint*)node[1] = node[0];
                ((nint*)node[0])[1] = node[1];
                --*FindSize();
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public IEnumerator<T> GetEnumerator() => Read().GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Where a field of the list is, itself or in one it derives from. -1 for none.</summary>
    private static int FindField(string name, string field)
    {
        ClassModel model = GameProgram.Current.GetClass(name);
        return model.Fields.Find(f => f.Name == field)?.Offset
            ?? model.Bases.Select(b => FindField(b.Name, field) is >= 0 and int inner ? b.Offset + inner : -1).FirstOrDefault(o => o >= 0, -1);
    }

    /// <summary>A list of nodes is a ring: it holds its end, that leads to the first one.</summary>
    private nint* FindRing() => FindField(_list.Layout.Name, "oEnd_") is >= 0 and int offset ? (nint*)_list.Field(offset)
        : throw new NotSupportedException($"SunNet cannot change a {_list.Layout.Name}.");

    private int* FindSize() => (int*)_list.Field(FindField(_list.Layout.Name, "mSize"));

    private List<T> Read()
    {
        var items = new List<T>();
        string name = _list.Layout.Name;
        if (_list is JSUPtrList support)
        {
            for (JSUPtrLink link = support.mHead; link is not null && items.Count < Most; link = link.mNext)
            {
                Add(link.mData);
            }
        }
        else if (FindField(name, "pBegin_") is >= 0 and int begin)
        {
            for (nint* at = *(nint**)_list.Field(begin); at < *(nint**)_list.Field(FindField(name, "pEnd_")) && items.Count < Most; at++)
            {
                Add(*at);
            }
        }
        else
        {
            nint* end = FindRing();
            for (nint* node = (nint*)*end; node != end && node is not null && items.Count < Most; node = (nint*)*node)
            {
                Add(node[2]);
            }
        }

        return items;

        void Add(nint address)
        {
            if (GameClass.At<T>(address) is { } item)
            {
                items.Add(item);
            }
        }
    }
}
