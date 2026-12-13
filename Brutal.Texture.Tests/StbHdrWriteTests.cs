using System.Runtime.InteropServices;
using Brutal.TextureApi;

namespace Brutal.Texture.Tests;

public class StbHdrWriteTests
{
    private static string TempFile(string extension) =>
        Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}{extension}");

    [Fact]
    public void Float_texture_can_be_saved_as_hdr()
    {
        // 2x2 RGB float, every channel 0.5
        var texels = new float[2 * 2 * 3];
        Array.Fill(texels, 0.5f);
        var path = TempFile(".hdr");
        try
        {
            Brutal.TextureApi.Stb.Writer.SaveToFile(
                new TextureDescriptor
                {
                    Data = MemoryMarshal.AsBytes(texels.AsSpan()),
                    Format = TextureFormat.R32G32B32_SFloat,
                    Extent = new TexelCount3(2, 2, 1),
                    LayerCount = 1,
                    MipmapCount = 1,
                    FaceCount = 1,
                    IsCubemap = false,
                },
                path
            );

            var loaded = TextureLoader.LoadFromFile(path);
            try
            {
                Assert.Equal(TextureFormat.R32G32B32_SFloat, loaded.Format);
                Assert.Equal(new TexelCount3(2, 2, 1), loaded.Extent);
                Assert.Equal(0.5f, MemoryMarshal.Cast<byte, float>(loaded.Data)[0], 2);
            }
            finally
            {
                TextureLoader.Unload(loaded);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Eight_bit_texture_is_still_rejected_for_hdr()
    {
        var path = TempFile(".hdr");
        var exception = Assert.Throws<Brutal.TextureApi.Stb.StbTextureWriteException>(() =>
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
            )
        );
        Assert.Contains(".hdr", exception.Message);
    }

    [Fact]
    public void Float_texture_is_still_rejected_for_png()
    {
        var path = TempFile(".png");
        Assert.Throws<Brutal.TextureApi.Stb.StbTextureWriteException>(() =>
            Brutal.TextureApi.Stb.Writer.SaveToFile(
                new TextureDescriptor
                {
                    Data = new byte[2 * 2 * 12],
                    Format = TextureFormat.R32G32B32_SFloat,
                    Extent = new TexelCount3(2, 2, 1),
                    LayerCount = 1,
                    MipmapCount = 1,
                    FaceCount = 1,
                    IsCubemap = false,
                },
                path
            )
        );
    }
}
