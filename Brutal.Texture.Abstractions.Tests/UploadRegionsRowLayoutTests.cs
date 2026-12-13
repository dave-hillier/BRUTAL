using Brutal.TextureApi;
using Brutal.TextureApi.Abstractions;

namespace Brutal.Texture.Abstractions.Tests;

public class UploadRegionsRowLayoutTests
{
    // RGB8 4x4 with two levels, laid out like a KTX version 1 file: rows padded to 4 bytes.
    // Level 0: 4 texels * 3 bytes = 12 bytes per row, no padding, 48 bytes.
    // Level 1: 2 texels * 3 bytes = 6 bytes per row, padded to 8, 16 bytes. It follows level 0 directly.
    private static GenericTexture RowPaddedRgb8()
    {
        var info = new GenericTexture.CreateInfo
        {
            Format = TextureFormat.R8G8B8_UNorm,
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
                ByteLength = ByteSize.Of(48),
                RowPitch = ByteSize.Of(12),
            },
            new()
            {
                StartByteOffset = ByteSize.Of(48),
                ByteLength = ByteSize.Of(16),
                RowPitch = ByteSize.Of(8),
            },
        };
        return new GenericTexture(info, ByteSize.Of(64), ranges);
    }

    private static StagingRegion RegionContaining(StageUploadRegions regions, int sourceOffset) =>
        regions.StageBufferRegions.Single(region =>
            sourceOffset >= (int)region.SourceStartOffset
            && sourceOffset < (int)region.SourceStartOffset + (int)region.SizeInBytes
        );

    [Fact]
    public void Each_level_is_staged_with_its_own_row_pitch()
    {
        var texture = RowPaddedRgb8();
        try
        {
            var regions = UploadRegions.Build(texture);

            Assert.Equal(12, (int)RegionContaining(regions, 0).RowPitch);
            Assert.Equal(8, (int)RegionContaining(regions, 48).RowPitch);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Each_level_is_staged_with_its_own_row_width()
    {
        var texture = RowPaddedRgb8();
        try
        {
            var regions = UploadRegions.Build(texture);

            Assert.Equal(4, RegionContaining(regions, 0).RowWidthInBlocks);
            Assert.Equal(2, RegionContaining(regions, 48).RowWidthInBlocks);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Layers_of_one_level_are_still_staged_as_one_region()
    {
        // 2 layers of 2x2 RGBA8, back to back: same row layout, so one copy is enough
        var info = new GenericTexture.CreateInfo
        {
            Format = TextureFormat.R8G8B8A8_UNorm,
            Extent = new TexelCount3(2, 2, 1),
            LayerCount = 2,
            LevelCount = 1,
            FaceCount = 1,
            IsCubemap = false,
            IsArray = true,
            DimensionCount = 2,
        };
        var ranges = new GenericTexture.CreateImageRange[]
        {
            new()
            {
                StartByteOffset = ByteSize.Of(0),
                ByteLength = ByteSize.Of(16),
                RowPitch = ByteSize.Of(8),
            },
            new()
            {
                StartByteOffset = ByteSize.Of(16),
                ByteLength = ByteSize.Of(16),
                RowPitch = ByteSize.Of(8),
            },
        };
        var texture = new GenericTexture(info, ByteSize.Of(32), ranges);
        try
        {
            var regions = UploadRegions.Build(texture);

            var region = Assert.Single(regions.StageBufferRegions);
            Assert.Equal(32, (int)region.SizeInBytes);
        }
        finally
        {
            texture.Destroy();
        }
    }
}
