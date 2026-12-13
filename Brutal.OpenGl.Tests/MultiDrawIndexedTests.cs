using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.OpenGlApi;

namespace Brutal.OpenGl.Tests;

// No GL context: the test swaps the two native entry points for functions that record what they are given.
public sealed unsafe class MultiDrawIndexedTests : IDisposable
{
    private static readonly List<nint> SeenOffsets = [];

    private readonly delegate* unmanaged[Cdecl]<GlEnum, int*, GlEnum, void**, int, void> _savedMultiDraw =
        OpenGlApi.OpenGl.Native.glMultiDrawElements;

    private readonly delegate* unmanaged[Cdecl]<GlEnum, int*, GlEnum, void**, int, int*, void> _savedMultiDrawBase =
        OpenGlApi.OpenGl.Native.glMultiDrawElementsBaseVertex;

    public MultiDrawIndexedTests()
    {
        SeenOffsets.Clear();
        OpenGlApi.OpenGl.Native.glMultiDrawElements = &FakeMultiDrawElements;
        OpenGlApi.OpenGl.Native.glMultiDrawElementsBaseVertex = &FakeMultiDrawElementsBaseVertex;
    }

    public void Dispose()
    {
        OpenGlApi.OpenGl.Native.glMultiDrawElements = _savedMultiDraw;
        OpenGlApi.OpenGl.Native.glMultiDrawElementsBaseVertex = _savedMultiDrawBase;
    }

    // glMultiDrawElements(GLenum mode, const GLsizei* count, GLenum type, const void* const* indices, GLsizei drawcount):
    // "indices" is an array of drawcount pointer-sized offsets.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FakeMultiDrawElements(GlEnum mode, int* count, GlEnum type, void** indices, int drawCount)
    {
        for (var i = 0; i < drawCount; i++)
            SeenOffsets.Add((nint)indices[i]);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FakeMultiDrawElementsBaseVertex(
        GlEnum mode,
        int* count,
        GlEnum type,
        void** indices,
        int drawCount,
        int* baseVertex
    )
    {
        for (var i = 0; i < drawCount; i++)
            SeenOffsets.Add((nint)indices[i]);
    }

    // The two draws use the first two entries of a four-entry array, so that code which reads two
    // 8-byte values from it stays inside the array.
    private static readonly int[] Counts = [6, 6, 0, 0];
    private static readonly int[] Offsets = [0, 12, 24, 36];

    [Fact]
    public void MultiDrawIndexed_GivesOpenGlTheOffsetsItWasGiven()
    {
        OpenGlApi.OpenGl.MultiDrawIndexed(
            GlTopology.Triangles,
            GlIndexType.UShort,
            Counts.AsSpan(0, 2),
            Offsets.AsSpan(0, 2)
        );

        Assert.Equal(new nint[] { 0, 12 }, SeenOffsets);
    }

    [Fact]
    public void MultiDrawIndexed_WithBaseVertices_GivesOpenGlTheOffsetsItWasGiven()
    {
        OpenGlApi.OpenGl.MultiDrawIndexed(
            GlTopology.Triangles,
            GlIndexType.UShort,
            Counts.AsSpan(0, 2),
            Offsets.AsSpan(0, 2),
            new[] { 0, 100 }
        );

        Assert.Equal(new nint[] { 0, 12 }, SeenOffsets);
    }
}
