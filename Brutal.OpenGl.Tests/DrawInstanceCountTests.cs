using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.OpenGlApi;

namespace Brutal.OpenGl.Tests;

// No GL context: the test swaps the native entry points for functions that record the calls.
public sealed unsafe class DrawInstanceCountTests : IDisposable
{
    private static readonly List<string> Calls = [];

    private readonly delegate* unmanaged[Cdecl]<GlEnum, int, int, void> _savedDrawArrays =
        OpenGlApi.OpenGl.Native.glDrawArrays;

    private readonly delegate* unmanaged[Cdecl]<GlEnum, int, int, int, void> _savedDrawArraysInstanced =
        OpenGlApi.OpenGl.Native.glDrawArraysInstanced;

    public DrawInstanceCountTests()
    {
        Calls.Clear();
        OpenGlApi.OpenGl.Native.glDrawArrays = &FakeDrawArrays;
        OpenGlApi.OpenGl.Native.glDrawArraysInstanced = &FakeDrawArraysInstanced;
    }

    public void Dispose()
    {
        OpenGlApi.OpenGl.Native.glDrawArrays = _savedDrawArrays;
        OpenGlApi.OpenGl.Native.glDrawArraysInstanced = _savedDrawArraysInstanced;
    }

    // glDrawArrays always draws exactly one instance.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FakeDrawArrays(GlEnum mode, int first, int count) =>
        Calls.Add($"glDrawArrays(first={first}, count={count}) -> 1 instance");

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FakeDrawArraysInstanced(GlEnum mode, int first, int count, int instanceCount) =>
        Calls.Add($"glDrawArraysInstanced(first={first}, count={count}, instances={instanceCount})");

    [Fact]
    public void Draw_WithZeroInstances_DoesNotDrawAnInstance()
    {
        OpenGlApi.OpenGl.Draw(GlTopology.Triangles, vertexCount: 3, instanceCount: 0, vertexOffset: 0, firstInstance: 0);

        Assert.DoesNotContain(Calls, call => call.StartsWith("glDrawArrays("));
    }

    [Fact]
    public void Draw_WithOneInstance_StillUsesPlainDrawArrays()
    {
        OpenGlApi.OpenGl.Draw(GlTopology.Triangles, vertexCount: 3, instanceCount: 1, vertexOffset: 0, firstInstance: 0);

        Assert.Equal(["glDrawArrays(first=0, count=3) -> 1 instance"], Calls);
    }
}
