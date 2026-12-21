namespace SunNet.Native;

/// <summary>Triangles given to the game.</summary>
internal static class Triangles
{
    public static void Check(int corners)
    {
        if (corners == 0 || corners % 3 != 0)
        {
            throw new ArgumentException($"Triangles have three corners each: {corners} do not make whole ones.", nameof(corners));
        }
    }
}
