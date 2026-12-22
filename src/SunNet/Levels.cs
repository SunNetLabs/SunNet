using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The levels the player added to the game. Their Shines never count among the game's own. Mod API 1.9: on an older game each member throws <see cref="NotSupportedException"/>.</summary>
public static unsafe class Levels
{
    private static bool _listed;

    /// <summary>All of them, by name. Read again each time.</summary>
    public static CustomLevel[] All
    {
        get
        {
            Need(Table->Levels);
            var levels = new List<CustomLevel>();
            for (int i = 0, count = Table->Levels->Count(); i < count; i++)
            {
                if (Read(i) is { } level)
                {
                    levels.Add(level);
                }
            }

            return [.. levels];
        }
    }

    /// <summary>The one Mario is in, or null.</summary>
    public static CustomLevel? Current
    {
        get
        {
            Need(Table->Levels);

            // The game looks for the one it is in among those it listed, and lists them only when it is asked how many there are.
            if (!_listed)
            {
                _ = Table->Levels->Count();
                _listed = true;
            }

            return Table->Levels->Current() is >= 0 and int index ? Read(index) : null;
        }
    }

    /// <summary>The Shines of all of them that the save file has.</summary>
    public static int ShinesFound
    {
        get
        {
            Need(Table->Levels);
            return Table->Levels->SpecialShines();
        }
    }

    /// <summary>A Shine leads to the next episode Mario has no Shine of, and a lost life starts the stage again, until this mod is unloaded. Otherwise both take him back where he came from.</summary>
    public static bool GoesOn
    {
        get
        {
            Need(Table->Levels);
            return Table->Levels->AfterShine() != 0;
        }

        set
        {
            Need(Table->Levels);
            Undo.Note(nameof(GoesOn), static () => Table->Levels->SetAfterShine(0));
            Table->Levels->SetAfterShine(value ? 1 : 0);
        }
    }

    /// <summary>Takes Mario to one of them.</summary>
    /// <param name="id">Its id.</param>
    /// <returns>False when there is no such level, or no stage is played.</returns>
    public static bool Enter(string id)
    {
        Need(Table->Levels);

        // The player may add one meanwhile: the number of each is good for now only.
        for (int i = 0, count = Table->Levels->Count(); i < count; i++)
        {
            if (Read(i)?.Id == id)
            {
                return Table->Levels->Enter(i) != 0;
            }
        }

        return false;
    }

    private static CustomLevel? Read(int index)
    {
        var info = new SmsLevelInfo { Size = (uint)sizeof(SmsLevelInfo) };
        return Table->Levels->Info(index, &info) == 0 ? null : new CustomLevel(
            NativeText.Read(info.Id, 64), NativeText.ReadFromFile(info.Name, 64), NativeText.ReadFromFile(info.Author, 64), NativeText.ReadFromFile(info.Description, 256),
            NativeText.Read(info.Folder, 260), info.Shines, info.BlueCoins, info.GotShines, info.GotBlueCoins);
    }
}
