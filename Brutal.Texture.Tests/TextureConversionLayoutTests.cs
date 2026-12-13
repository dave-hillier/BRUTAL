using Brutal.KtxApi;
using Brutal.Numerics;
using Brutal.TextureApi;
using Brutal.TextureApi.Gli;
using Gli = Brutal.GliApi.Gli;
using KtxTexture = Brutal.TextureApi.Ktx.KtxTexture;

namespace Brutal.Texture.Tests;

// Each texture type lays its images out differently in Data: KTX2 stores the smallest mip level first,
// GLI the largest first, and KTX version 1 pads rows to 4 bytes. These tests convert between them.
public class TextureConversionLayoutTests
{
    private const byte Level0 = 0xAA;
    private const byte Level1 = 0xBB;

    private static string TempFile(string extension) =>
        Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}{extension}");

    private static byte[] Filled(int length, byte value)
    {
        var bytes = new byte[length];
        Array.Fill(bytes, value);
        return bytes;
    }

    // 4x4 RGBA8 with 2 levels: level 0 (64 bytes) is all 0xAA, level 1 (2x2, 16 bytes) is all 0xBB
    private static KtxTexture Ktx2WithTwoLevels()
    {
        var createInfo = new KtxTextureCreateInfo
        {
            BaseWidth = 4,
            BaseHeight = 4,
            BaseDepth = 1,
            NumDimensions = 2,
            NumLevels = 2,
            NumLayers = 1,
            NumFaces = 1,
            IsArray = false,
            GenerateMipmaps = false,
            VkFormat = (uint)TextureFormat.R8G8B8A8_UNorm,
        };
        Assert.Equal(
            KtxErrorCode.Success,
            KtxTexture2.Create(ref createInfo, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var handle)
        );
        var texture = new KtxTexture(handle);
        texture.ImageData(0, 0, 0).Fill(Level0);
        texture.ImageData(1, 0, 0).Fill(Level1);
        return texture;
    }

    // The same texture as Ktx2WithTwoLevels, held by GLI
    private static GliTexture GliWithTwoLevels()
    {
        var texture = new GliTexture(
            new Gli.Texture(
                Gli.Target._2D,
                Gli.Format.RGBA8_UNorm_Pack8,
                new int3(4, 4, 1),
                1,
                1,
                2,
                Gli.Swizzles.Identity
            )
        );
        texture.ImageData(0, 0, 0).Fill(Level0);
        texture.ImageData(1, 0, 0).Fill(Level1);
        return texture;
    }

    // 5x5 RGB8 KTX version 1. Rows are 15 bytes padded to 16. Texel (x, y) is (x, y, 0x77), padding is 0xEE.
    private static unsafe KtxTexture Ktx1WithPaddedRows()
    {
        var createInfo = new KtxTextureCreateInfo
        {
            GlInternalformat = 0x8051, // GL_RGB8
            BaseWidth = 5,
            BaseHeight = 5,
            BaseDepth = 1,
            NumDimensions = 2,
            NumLevels = 1,
            NumLayers = 1,
            NumFaces = 1,
            IsArray = false,
            GenerateMipmaps = false,
        };
        Assert.Equal(
            KtxErrorCode.Success,
            KtxTexture1.Create(ref createInfo, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var handle)
        );
        var texture = new KtxTexture(new KtxTextureHandle(*(nint*)&handle));
        Assert.Equal(16, (int)texture.RowPitch(0));

        var image = texture.ImageData(0, 0, 0);
        Assert.Equal(80, image.Length);
        image.Fill(0xEE);
        for (var y = 0; y < 5; y++)
        for (var x = 0; x < 5; x++)
        {
            image[y * 16 + x * 3] = (byte)x;
            image[y * 16 + x * 3 + 1] = (byte)y;
            image[y * 16 + x * 3 + 2] = 0x77;
        }
        return texture;
    }

    private static byte[] FiveByFiveTexels()
    {
        var texels = new byte[5 * 5 * 3];
        for (var y = 0; y < 5; y++)
        for (var x = 0; x < 5; x++)
        {
            texels[(y * 5 + x) * 3] = (byte)x;
            texels[(y * 5 + x) * 3 + 1] = (byte)y;
            texels[(y * 5 + x) * 3 + 2] = 0x77;
        }
        return texels;
    }

    [Fact]
    public void Converting_a_mipmapped_gli_texture_to_ktx2_keeps_each_level()
    {
        var source = GliWithTwoLevels();
        var converted = Brutal.TextureApi.Ktx.Converter.ToV2KtxTexture(source);
        try
        {
            Assert.Equal(Filled(64, Level0), converted.ImageData(0, 0, 0).ToArray());
            Assert.Equal(Filled(16, Level1), converted.ImageData(1, 0, 0).ToArray());
        }
        finally
        {
            source.Destroy();
            converted.Destroy();
        }
    }

    [Fact]
    public void Converting_a_mipmapped_ktx2_texture_to_gli_keeps_each_level()
    {
        var source = Ktx2WithTwoLevels();
        var converted = source.ToGliTexture();
        try
        {
            Assert.Equal(Filled(64, Level0), converted.ImageData(0, 0, 0).ToArray());
            Assert.Equal(Filled(16, Level1), converted.ImageData(1, 0, 0).ToArray());
        }
        finally
        {
            source.Destroy();
            converted.Destroy();
        }
    }

    [Fact]
    public void Saving_a_mipmapped_ktx2_texture_as_dds_keeps_each_level()
    {
        var source = Ktx2WithTwoLevels();
        var path = TempFile(".dds");
        try
        {
            TextureWriter.SaveToFile(source, path);

            var saved = Brutal.TextureApi.Gli.Loader.LoadFromFile(path);
            try
            {
                Assert.Equal(Filled(64, Level0), saved.ImageData(0, 0, 0).ToArray());
                Assert.Equal(Filled(16, Level1), saved.ImageData(1, 0, 0).ToArray());
            }
            finally
            {
                saved.Destroy();
            }
        }
        finally
        {
            source.Destroy();
            File.Delete(path);
        }
    }

    [Fact]
    public void Saving_a_mipmapped_gli_texture_as_ktx2_keeps_each_level()
    {
        var source = GliWithTwoLevels();
        var path = TempFile(".ktx2");
        try
        {
            TextureWriter.SaveToFile(source, path);

            var saved = Brutal.TextureApi.Ktx.Loader.LoadFromFile(path);
            try
            {
                Assert.Equal(Filled(64, Level0), saved.ImageData(0, 0, 0).ToArray());
                Assert.Equal(Filled(16, Level1), saved.ImageData(1, 0, 0).ToArray());
            }
            finally
            {
                saved.Destroy();
            }
        }
        finally
        {
            source.Destroy();
            File.Delete(path);
        }
    }

    [Fact]
    public void Saving_a_mipmapped_ktx2_texture_as_png_writes_the_base_level()
    {
        var source = Ktx2WithTwoLevels();
        var path = TempFile(".png");
        try
        {
            TextureWriter.SaveToFile(source, path);

            var saved = Brutal.TextureApi.Stb.Loader.LoadFromFile(path);
            try
            {
                Assert.Equal(Filled(64, Level0), saved.Data.ToArray());
            }
            finally
            {
                saved.Destroy();
            }
        }
        finally
        {
            source.Destroy();
            File.Delete(path);
        }
    }

    [Fact]
    public void Saving_a_row_padded_ktx1_texture_as_png_leaves_the_padding_out()
    {
        var source = Ktx1WithPaddedRows();
        var path = TempFile(".png");
        try
        {
            TextureWriter.SaveToFile(source, path);

            var saved = Brutal.TextureApi.Stb.Loader.LoadFromFile(path);
            try
            {
                Assert.Equal(FiveByFiveTexels(), saved.Data.ToArray());
            }
            finally
            {
                saved.Destroy();
            }
        }
        finally
        {
            source.Destroy();
            File.Delete(path);
        }
    }

    [Fact]
    public void Converting_a_row_padded_ktx1_texture_to_gli_leaves_the_padding_out()
    {
        var source = Ktx1WithPaddedRows();
        try
        {
            GliTexture? converted = null;
            var exception = Record.Exception(() => converted = source.ToGliTexture());
            try
            {
                Assert.Null(exception);
                Assert.Equal(FiveByFiveTexels(), converted!.Data.ToArray());
            }
            finally
            {
                converted?.Destroy();
            }
        }
        finally
        {
            source.Destroy();
        }
    }
}
