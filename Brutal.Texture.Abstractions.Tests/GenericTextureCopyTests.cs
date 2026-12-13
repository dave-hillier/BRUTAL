using Brutal.TextureApi;
using Brutal.TextureApi.Abstractions;

namespace Brutal.Texture.Abstractions.Tests;

public class GenericTextureCopyTests
{
    // 4x4 RGBA8 with two levels: level 0 is 64 bytes of 0xAA, level 1 is 16 bytes of 0xBB
    private static GenericTexture TwoLevelRgba8()
    {
        var info = new GenericTexture.CreateInfo
        {
            Format = TextureFormat.R8G8B8A8_UNorm,
            Extent = new TexelCount3(4, 4, 1),
            LayerCount = 1,
            LevelCount = 2,
            FaceCount = 1,
            IsCubemap = false,
            IsArray = false,
            DimensionCount = 2,
        };
        var ranges = new GenericTexture.CreateImageRange[]
        {
            new()
            {
                StartByteOffset = ByteSize.Of(0),
                ByteLength = ByteSize.Of(64),
                RowPitch = ByteSize.Of(16),
            },
            new()
            {
                StartByteOffset = ByteSize.Of(64),
                ByteLength = ByteSize.Of(16),
                RowPitch = ByteSize.Of(8),
            },
        };
        var texture = new GenericTexture(info, ByteSize.Of(80), ranges);
        texture.ImageData(0, 0, 0).Fill(0xAA);
        texture.ImageData(1, 0, 0).Fill(0xBB);
        return texture;
    }

    [Fact]
    public void Copy_of_a_mipmapped_texture_returns_level_zero_for_level_zero()
    {
        var source = TwoLevelRgba8();
        var copy = new GenericTexture(source);
        try
        {
            Assert.Equal(64, copy.ImageData(0, 0, 0).Length);
            Assert.Equal(0xAA, copy.ImageData(0, 0, 0)[0]);
        }
        finally
        {
            source.Destroy();
            copy.Destroy();
        }
    }

    [Fact]
    public void Copy_of_a_mipmapped_texture_keeps_the_lower_levels()
    {
        var source = TwoLevelRgba8();
        var copy = new GenericTexture(source);
        try
        {
            Assert.Equal(16, copy.ImageData(1, 0, 0).Length);
            Assert.Equal(0xBB, copy.ImageData(1, 0, 0)[0]);
        }
        finally
        {
            source.Destroy();
            copy.Destroy();
        }
    }

    [Fact]
    public void Copy_of_an_array_texture_keeps_every_layer()
    {
        // 2x2 RGBA8, 3 layers of 16 bytes each, filled with 1, 2, 3
        var info = new GenericTexture.CreateInfo
        {
            Format = TextureFormat.R8G8B8A8_UNorm,
            Extent = new TexelCount3(2, 2, 1),
            LayerCount = 3,
            LevelCount = 1,
            FaceCount = 1,
            IsCubemap = false,
            IsArray = true,
            DimensionCount = 2,
        };
        var ranges = new GenericTexture.CreateImageRange[3];
        for (var layer = 0; layer < 3; layer++)
            ranges[layer] = new()
            {
                StartByteOffset = ByteSize.Of(16 * layer),
                ByteLength = ByteSize.Of(16),
                RowPitch = ByteSize.Of(8),
            };
        var source = new GenericTexture(info, ByteSize.Of(48), ranges);
        for (var layer = 0; layer < 3; layer++)
            source.ImageData(0, layer, 0).Fill((byte)(layer + 1));

        var copy = new GenericTexture(source);
        try
        {
            Assert.Equal(
                [1, 2, 3],
                [copy.ImageData(0, 0, 0)[0], copy.ImageData(0, 1, 0)[0], copy.ImageData(0, 2, 0)[0]]
            );
        }
        finally
        {
            source.Destroy();
            copy.Destroy();
        }
    }
}
