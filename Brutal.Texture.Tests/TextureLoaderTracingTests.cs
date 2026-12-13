using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.TextureApi;

namespace Brutal.Texture.Tests;

public class TextureLoaderTracingTests
{
    private static string WritePng()
    {
        var path = Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}.png");
        Brutal.TextureApi.Stb.Writer.SaveToFile(
            new TextureDescriptor
            {
                Data = new byte[2 * 2 * 4],
                Format = TextureFormat.R8G8B8A8_UNorm,
                Extent = new TexelCount3(2, 2, 1),
                LayerCount = 1,
                MipmapCount = 1,
                FaceCount = 1,
                IsCubemap = false,
            },
            path
        );
        return path;
    }

    // A destroyed StbTexture hands out a span over a null pointer
    private static bool IsDestroyed(ITexture texture) =>
        Unsafe.IsNullRef(ref MemoryMarshal.GetReference(texture.Data));

    [Fact]
    public void Texture_loaded_before_tracing_was_enabled_can_be_unloaded()
    {
        var path = WritePng();
        try
        {
            TextureLoader.Diagnostics.EnableLoadTracing(false);
            var texture = TextureLoader.LoadFromFile(path);

            TextureLoader.Diagnostics.EnableLoadTracing(true);
            var exception = Record.Exception(() => TextureLoader.Unload(texture));

            Assert.Null(exception);
            Assert.True(IsDestroyed(texture), "the texture's native memory was not freed");
        }
        finally
        {
            TextureLoader.Diagnostics.EnableLoadTracing(false);
            File.Delete(path);
        }
    }

    [Fact]
    public void Texture_loaded_before_tracing_was_restarted_can_be_unloaded()
    {
        var path = WritePng();
        try
        {
            TextureLoader.Diagnostics.EnableLoadTracing(true);
            var texture = TextureLoader.LoadFromFile(path);

            // Turning tracing off forgets every traced texture
            TextureLoader.Diagnostics.EnableLoadTracing(false);
            TextureLoader.Diagnostics.EnableLoadTracing(true);
            var exception = Record.Exception(() => TextureLoader.Unload(texture));

            Assert.Null(exception);
            Assert.True(IsDestroyed(texture), "the texture's native memory was not freed");
        }
        finally
        {
            TextureLoader.Diagnostics.EnableLoadTracing(false);
            File.Delete(path);
        }
    }

    [Fact]
    public void Traced_texture_is_listed_until_it_is_unloaded()
    {
        var path = WritePng();
        try
        {
            TextureLoader.Diagnostics.EnableLoadTracing(true);
            var texture = TextureLoader.LoadFromFile(path);
            Assert.Contains(TextureLoader.Diagnostics.GetCurrentTracedLoads(), trace => ReferenceEquals(trace.Instance, texture));

            TextureLoader.Unload(texture);
            Assert.DoesNotContain(
                TextureLoader.Diagnostics.GetCurrentTracedLoads(),
                trace => ReferenceEquals(trace.Instance, texture)
            );
        }
        finally
        {
            TextureLoader.Diagnostics.EnableLoadTracing(false);
            File.Delete(path);
        }
    }
}
