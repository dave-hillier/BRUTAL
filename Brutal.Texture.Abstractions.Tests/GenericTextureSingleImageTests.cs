using Brutal.TextureApi;
using Brutal.TextureApi.Abstractions;

namespace Brutal.Texture.Abstractions.Tests;

public class GenericTextureSingleImageTests
{
    private static GenericTexture.CreateInfo SingleImage(TextureFormat format, int width, int height) =>
        new()
        {
            Format = format,
            Extent = new TexelCount3(width, height, 1),
            LayerCount = 1,
            LevelCount = 1,
            FaceCount = 1,
            IsCubemap = false,
            IsArray = false,
            DimensionCount = 2,
        };

    [Fact]
    public void Single_image_block_compressed_texture_can_omit_the_image_ranges()
    {
        // 8x8 BC1 is 2x2 blocks of 8 bytes: 32 bytes, 16 bytes per row of blocks
        var texture = new GenericTexture(SingleImage(TextureFormat.BC1Rgb_UNorm_Block, 8, 8), ByteSize.Of(32));
        try
        {
            Assert.Equal(32, texture.ImageData(0, 0, 0).Length);
            Assert.Equal(16, (int)texture.RowPitch(0));
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Single_image_block_compressed_texture_reports_the_row_pitch_in_blocks()
    {
        // 8x8 BC7 is 2x2 blocks of 16 bytes: 64 bytes, 32 bytes per row of blocks
        var texture = new GenericTexture(SingleImage(TextureFormat.BC7_UNorm_Block, 8, 8), ByteSize.Of(64));
        try
        {
            Assert.Equal(32, (int)texture.RowPitch(0));
            Assert.False(new TextureMemoryLayout(texture).ImageLayout(0).IsRowPadded);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Single_image_uncompressed_texture_still_reports_one_row_of_texels()
    {
        var texture = new GenericTexture(SingleImage(TextureFormat.R8G8B8A8_UNorm, 8, 4), ByteSize.Of(8 * 4 * 4));
        try
        {
            Assert.Equal(32, (int)texture.RowPitch(0));
        }
        finally
        {
            texture.Destroy();
        }
    }
}
