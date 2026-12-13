using System.Diagnostics;
using Brutal.TextureApi;

namespace Brutal.Texture.Tests;

public class KtxWriterDescriptorLeakTests
{
    private static long ResidentBytes()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        return process.WorkingSet64;
    }

    [Fact]
    public void Saving_a_TextureDescriptor_as_ktx2_frees_the_temporary_native_texture()
    {
        // 2048x2048 RGBA8 is 16 MiB. Each save makes a native copy of it.
        const int Size = 2048;
        const int Saves = 20;
        var data = new byte[Size * Size * 4];
        Array.Fill(data, (byte)0x5A);
        var path = Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}.ktx2");

        void SaveOnce() =>
            Brutal.TextureApi.Ktx.Writer.SaveToFile(
                new TextureDescriptor
                {
                    Data = data,
                    Format = TextureFormat.R8G8B8A8_UNorm,
                    Extent = new TexelCount3(Size, Size, 1),
                    LayerCount = 1,
                    MipmapCount = 1,
                    FaceCount = 1,
                    IsCubemap = false,
                },
                path
            );

        try
        {
            SaveOnce(); // warm up, so one-off allocations are not counted
            var before = ResidentBytes();
            for (var i = 0; i < Saves; i++)
                SaveOnce();
            var grownMiB = (ResidentBytes() - before) / (1024.0 * 1024.0);

            // 20 leaked copies are 320 MiB. Allow 4 copies' worth of noise.
            Assert.True(
                grownMiB < 64,
                $"resident memory grew by {grownMiB:F0} MiB over {Saves} saves of a 16 MiB texture"
            );
        }
        finally
        {
            File.Delete(path);
        }
    }
}
