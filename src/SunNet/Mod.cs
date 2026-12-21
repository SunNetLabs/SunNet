using SunNet.Native;

namespace SunNet;

/// <summary>A mod. Derive one class from it: the game makes it as it starts.</summary>
public abstract unsafe class Mod
{
    /// <summary>The mod's id: the name of its folder.</summary>
    public static string Id => NativeText.Read(NativeApi.Table->Core->ModId(NativeApi.Mod)) ?? "";

    /// <summary>The mod's folder, to read its files from.</summary>
    public static string Folder => NativeText.Read(NativeApi.Table->Core->ModDir(NativeApi.Mod)) ?? "";

    /// <summary>A folder the mod may write to, made on first use.</summary>
    public static string DataFolder => NativeText.Read(NativeApi.Table->Core->DataDir(NativeApi.Mod)) ?? "";

    /// <summary>A value of the mod's mod.ini, or null.</summary>
    /// <param name="key">Its key.</param>
    public static string? Info(string key)
    {
        fixed (byte* text = NativeText.Bytes(key))
        {
            return NativeText.Read(NativeApi.Table->Core->ModInfo(NativeApi.Mod, text));
        }
    }

    /// <summary>Whether another mod is loaded.</summary>
    /// <param name="id">Its id.</param>
    public static bool IsLoaded(string id)
    {
        fixed (byte* text = NativeText.Bytes(id))
        {
            return NativeApi.Table->Core->IsLoaded(text) != 0;
        }
    }

    /// <summary>The game loads the mod: add the handlers here. An exception refuses the load.</summary>
    protected internal abstract void OnLoad();

    /// <summary>The game closes, or loads the mod again. The handlers are removed by themselves.</summary>
    protected internal virtual void OnUnload()
    {
    }
}
