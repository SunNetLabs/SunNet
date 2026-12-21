using System.Reflection;
using System.Runtime.InteropServices;

namespace SunNet.Tests;

/// <summary>The structs are laid out as clang lays out those of sms_mod.h.</summary>
public sealed class LayoutTests
{
    [Fact]
    public void StructsAreLaidOutAsInC()
    {
        Assert.NotEmpty(NativeLayouts.All);
        Assert.All(NativeLayouts.All, layout =>
        {
            FieldInfo[] fields = layout.Type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (layout.Type == typeof(System.Numerics.Vector3))
            {
                fields = [.. fields.OrderBy(f => f.Name)];
            }

            Assert.Equal(layout.Size, Marshal.SizeOf(layout.Type));
            Assert.Equal(layout.Offsets, fields.Select(f => (int)Marshal.OffsetOf(layout.Type, f.Name)));
        });
    }
}
