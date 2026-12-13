using System.Runtime.CompilerServices;
using Brutal.ImGuiApi;

namespace Brutal.ImGui.Tests;

public sealed class ImGuiTextFilterConstructorTests : IDisposable
{
    private readonly ImGuiContextPtr _context = ImGuiApi.ImGui.CreateContext();

    public void Dispose() => ImGuiApi.ImGui.DestroyContext(_context);

    private sealed class Holder
    {
        public ImGuiTextFilter Filter;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ImGuiTextFilter MakeFilter()
    {
        var filter = new ImGuiTextFilter("abc"u8);
        return filter;
    }

    // Overwrites the stack frame the constructor ran in, as any later call would.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void OverwriteDeadStack()
    {
        Span<byte> junk = stackalloc byte[4096];
        junk.Fill(0x7A);
    }

    [Fact]
    public void FilterBuiltByConstructor_StillMatchesAfterBeingStoredInAField()
    {
        var holder = new Holder { Filter = MakeFilter() };
        OverwriteDeadStack();

        Assert.True(holder.Filter.IsActive());
        Assert.True(holder.Filter.PassFilter("xx abc xx"u8), "filter \"abc\" rejected \"xx abc xx\"");
        Assert.False(holder.Filter.PassFilter("zzz"u8), "filter \"abc\" accepted \"zzz\"");
    }

    [Fact]
    public unsafe void Constructor_KeepsATerminatorWhenTheTextIsLongerThanTheBuffer()
    {
        var longText = new byte[300];
        longText.AsSpan().Fill((byte)'a');

        var filter = new ImGuiTextFilter(longText);

        Assert.Equal(0, filter.InputBuf[255]);
    }
}
