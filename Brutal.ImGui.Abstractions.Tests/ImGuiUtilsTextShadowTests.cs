using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Abstractions;
using Brutal.Numerics;
using ConsoleColor = Brutal.ImGuiApi.Abstractions.ConsoleColor;

namespace Brutal.ImGui.Abstractions.Tests;

public sealed class ImGuiUtilsTextShadowTests : IDisposable
{
    private readonly ImGuiContextPtr _context = ImGuiApi.ImGui.CreateContext();

    public void Dispose() => ImGuiApi.ImGui.DestroyContext(_context);

    [Fact]
    public void TextShadow_DrawsTheTextTwice_ShadowThenColour()
    {
        // Headless frame: no window or renderer, we only count the vertices ImGui emits (4 per glyph).
        var io = ImGuiApi.ImGui.GetIO();
        io.DisplaySize = new float2(800, 600);
        io.DeltaTime = 1f / 60f;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

        ImGuiApi.ImGui.NewFrame();
        ImGuiApi.ImGui.SetNextWindowSize(new float2(400, 300));
        ImGuiApi.ImGui.Begin("w"u8);
        var drawList = ImGuiApi.ImGui.GetWindowDrawList();

        var before = drawList.VtxBuffer.Count;
        ImGuiApi.ImGui.Text("Hello"u8);
        var plainVertices = drawList.VtxBuffer.Count - before;

        before = drawList.VtxBuffer.Count;
        ImGuiUtils.TextShadow("Hello"u8, ConsoleColor.Integer.Red);
        var shadowedVertices = drawList.VtxBuffer.Count - before;

        ImGuiApi.ImGui.End();
        ImGuiApi.ImGui.EndFrame();

        Assert.Equal(20, plainVertices);
        Assert.Equal(40, shadowedVertices);
    }
}
