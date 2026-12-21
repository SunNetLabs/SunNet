using SunNet.Engine;

/// <summary>Brings the buddy into each stage. What a stage holds goes with it, so there is a new one each time.</summary>
public sealed class BuddyMod : Mod
{
    private bool _isThere;

    protected override void OnLoad()
    {
        Events.StageLoaded += _ => _isThere = false;
        Events.Tick += _ => OnTick();
    }

    private void OnTick()
    {
        // Not in StageLoaded itself: a script saved in the middle of a stage would have missed it.
        if (Player.Exists && !_isThere)
        {
            _isThere = true;
            Scene.Add(new Buddy());
        }
    }
}
