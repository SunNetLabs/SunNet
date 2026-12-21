using SunNet.Hosting;

namespace SunNet.Engine;

/// <summary>The stage that is played, as the game itself has it: a tree of objects with names.</summary>
public static class Scene
{
    // The names the game's files give them.
    private static readonly string[] Groups = ["オブジェクトグループ", "敵グループ", "アイテムグループ", "マップグループ", "ＮＰＣグループ", "ボスグループ"];
    private static readonly List<nint> Added = [];

    // The groups that perform by themselves, by their number, as seen in the game. In the others it is up to the actors' manager, or to the
    // conductor for those that have none.
    private static readonly HashSet<uint> Performing = [0, 1, 2, 4, 6];

    /// <summary>Mario, or null outside of a stage.</summary>
    public static TMario? Mario => IsLoaded ? Globals.gpMarioOriginal : null;

    /// <summary>What runs the stage, or null outside of one.</summary>
    public static TMarDirector? Director => IsLoaded ? Globals.gpMarDirector : null;

    private static bool IsLoaded => Player.Exists;

    /// <summary>Finds an object by its name, and as the class it is to be.</summary>
    /// <typeparam name="T">Its class, or one it derives from.</typeparam>
    /// <param name="name">Its name: most are Japanese.</param>
    /// <returns>The object, or null when the stage has none of this name and class.</returns>
    public static T? Find<T>(string name)
        where T : GameClass, IGameClass<T>
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!IsLoaded || JDrama.TNameRefGen.instance is not { mRootNameRef: { } root })
        {
            return null;
        }

        CString text = name;
        return root.searchF(JDrama.TNameRef.calcKeyCode(text), text)?.As<T>();
    }

    /// <summary>The actors of a group.</summary>
    /// <param name="group">The group.</param>
    /// <exception cref="InvalidOperationException">No stage is played.</exception>
    public static GameItems<THitActor> Actors(SceneGroup group) => Find<TIdxGroupObj>(Groups[(int)group])?.Items
        ?? throw new InvalidOperationException($"There is no group for the {group} now: use it in a stage.");

    /// <summary>Gives an actor to the stage: from the next tick on the game has it perform, and hit what it touches.</summary>
    /// <remarks>What comes with a function of its own to enter the stage does not need it: <c>initAndRegister</c> of the objects.</remarks>
    /// <param name="actor">The actor. Nothing is done twice for one that is there.</param>
    /// <param name="group">The group it goes in.</param>
    /// <exception cref="InvalidOperationException">No stage is played.</exception>
    public static void Add(THitActor actor, SceneGroup group = SceneGroup.Enemies)
    {
        ArgumentNullException.ThrowIfNull(actor);
        GameItems<THitActor> actors = Actors(group);
        if (!actors.Contains(actor))
        {
            actors.Add(actor);
        }

        if (Performing.Contains(Find<TIdxGroupObj>(Groups[(int)group])!.unk20))
        {
            Note(actor);
        }
        else if (actor.As<TLiveActor>() is not { } live || (live.mManager is null && !Globals.gpConductor.unk30.Items.Contains(live)))
        {
            Add((JDrama.TViewObj)actor);
        }
    }

    /// <summary>Gives the stage something that performs, but touches nothing: from the next tick on the game calls it.</summary>
    /// <param name="performer">What performs.</param>
    /// <exception cref="InvalidOperationException">No stage is played.</exception>
    public static void Add(JDrama.TViewObj performer)
    {
        ArgumentNullException.ThrowIfNull(performer);
        GameItems<JDrama.TViewObj> others = IsLoaded ? Globals.gpConductor.unk40.Items : throw new InvalidOperationException("No stage is played.");
        if (!others.Contains(performer))
        {
            others.Add(performer);
        }

        Note(performer);
    }

    /// <summary>Takes something out of the stage: the game does not call it any more. Its memory comes back when the stage ends.</summary>
    /// <param name="performer">An actor, or anything that performs.</param>
    /// <returns>It was in the stage.</returns>
    public static bool Remove(JDrama.TViewObj performer)
    {
        ArgumentNullException.ThrowIfNull(performer);
        _ = Added.Remove(performer.Pointer);
        if (!IsLoaded)
        {
            return false;
        }

        // The addresses are what counts: an object of another class is in none of these lists.
        TConductor conductor = Globals.gpConductor;
        bool found = conductor.unk40.Items.Remove(performer);
        found |= conductor.unk30.Items.Remove(GameClass.At<TLiveActor>(performer.Pointer)!);
        THitActor actor = GameClass.At<THitActor>(performer.Pointer)!;
        return Groups.Aggregate(found, (before, group) => Find<TIdxGroupObj>(group)?.Items.Remove(actor) == true || before);
    }

    private static void Note(JDrama.TViewObj performer)
    {
        if (!Added.Contains(performer.Pointer))
        {
            Added.Add(performer.Pointer);
        }

        Undo.Note(typeof(Scene), RemoveAdded);
    }

    /// <summary>The mod goes, and what it put in the stage too. What a stage before this one had is in no group any more.</summary>
    private static void RemoveAdded()
    {
        nint[] added = [.. Added];
        Added.Clear();
        foreach (nint actor in added)
        {
            _ = Remove(GameClass.At<JDrama.TViewObj>(actor)!);
        }
    }
}
