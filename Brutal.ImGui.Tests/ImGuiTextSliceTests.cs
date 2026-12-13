using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace Brutal.ImGui.Tests;

public sealed class ImGuiTextSliceTests : IDisposable
{
    private readonly ImGuiContextPtr _context = ImGuiApi.ImGui.CreateContext();

    public void Dispose() => ImGuiApi.ImGui.DestroyContext(_context);

    [Fact]
    public void Text_OfASlice_DrawsOnlyTheSlice()
    {
        // Headless frame: no window or renderer, we only count the vertices ImGui emits (4 per glyph).
        var io = ImGuiApi.ImGui.GetIO();
        io.DisplaySize = new float2(800, 600);
        io.DeltaTime = 1f / 60f;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

        ImGuiApi.ImGui.NewFrame();
        ImGuiApi.ImGui.SetNextWindowSize(new float2(600, 300));
        ImGuiApi.ImGui.Begin("w"u8);
        var drawList = ImGuiApi.ImGui.GetWindowDrawList();

        // A buffer holding more than the part we want to show. The zero byte at the end keeps the
        // over-read inside the array, so the test is safe to run.
        byte[] record = "HelloSECRETSECRETSECRET\0"u8.ToArray();

        var before = drawList.VtxBuffer.Count;
        ImGuiApi.ImGui.Text("Hello"u8);
        var literalGlyphs = (drawList.VtxBuffer.Count - before) / 4;

        before = drawList.VtxBuffer.Count;
        ImGuiApi.ImGui.Text(record.AsSpan(0, 5));
        var sliceGlyphs = (drawList.VtxBuffer.Count - before) / 4;

        ImGuiApi.ImGui.End();
        ImGuiApi.ImGui.EndFrame();

        Assert.Equal(5, literalGlyphs);
        Assert.Equal(5, sliceGlyphs);
    }
}
