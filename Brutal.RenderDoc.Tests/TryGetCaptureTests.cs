using System.Text;

namespace Brutal.RenderDoc.Tests;

public class TryGetCaptureTests : IDisposable
{
    public TryGetCaptureTests() => FakeRenderDocApi.Install();

    public void Dispose() => FakeRenderDocApi.Uninstall();

    [Theory]
    [InlineData("/tmp/captures/frame_0001_abcdef.rdc")]
    [InlineData("/tmp/0123456789abcdef0123456.rdc")] // 32 bytes: crashed the test host before the fix
    [InlineData("a")]
    public void TryGetCapture_gives_native_a_buffer_big_enough_for_what_it_writes(string capturePath)
    {
        FakeRenderDocApi.CapturePath = Encoding.UTF8.GetBytes(capturePath);

        Assert.True(RenderDocApi.RenderDoc.TryGetCapture(0, out var path, out _));

        var bufferSize = RenderDocApi.RenderDoc.CapturePathBufferSize(FakeRenderDocApi.ReportedPathLength);
        Assert.True(
            FakeRenderDocApi.BytesWrittenToFilename <= bufferSize,
            $"native wrote {FakeRenderDocApi.BytesWrittenToFilename} bytes into a {bufferSize} byte stack buffer"
        );
        Assert.Equal(capturePath, Encoding.UTF8.GetString(path.AsSpan()));
    }
}
