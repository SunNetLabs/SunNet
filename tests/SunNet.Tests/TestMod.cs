namespace SunNet.Tests;

internal sealed class TestMod(Action? load = null, Action? unload = null) : Mod
{
    protected internal override void OnLoad() => load?.Invoke();

    protected internal override void OnUnload() => unload?.Invoke();
}
