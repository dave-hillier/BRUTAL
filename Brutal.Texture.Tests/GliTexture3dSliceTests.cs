using Brutal.Numerics;
using Brutal.TextureApi.Gli;
using Gli = Brutal.GliApi.Gli;

namespace Brutal.Texture.Tests;

public class GliTexture3dSliceTests
{
    // 8x8x8 RGBA8 with 3 levels: 8x8x8, 4x4x4, 2x2x2
    private static GliTexture Volume() =>
        new(
            new Gli.Texture(
                Gli.Target._3D,
                Gli.Format.RGBA8_UNorm_Pack8,
                new int3(8, 8, 8),
                1,
                1,
                3,
                Gli.Swizzles.Identity
            )
        );

    [Fact]
    public void Slices_of_the_base_level_are_one_slice_long()
    {
        var texture = Volume();
        try
        {
            Assert.Equal(8 * 8 * 4, texture.ImageData(0, 0, 0).Length);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Slices_of_lower_levels_are_one_slice_long()
    {
        var texture = Volume();
        try
        {
            // Level 1 is 4x4x4: a slice is 4 * 4 texels of 4 bytes. Level 2 is 2x2x2.
            Assert.Equal(4 * 4 * 4, texture.ImageData(1, 0, 0).Length);
            Assert.Equal(2 * 2 * 4, texture.ImageData(2, 0, 0).Length);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public unsafe void Slices_of_lower_levels_tile_the_whole_level()
    {
        var texture = Volume();
        try
        {
            // The 4 slices of level 1 are consecutive and together cover the level's 256 bytes
            Gli.Texture native = texture;
            var levelStart = native.ImageData(1);
            var levelSize = native.ImageSize(1);
            Assert.Equal(4 * 4 * 4 * 4, levelSize);

            for (var slice = 0; slice < 4; slice++)
            {
                fixed (byte* sliceStart = texture.ImageData(1, 0, slice))
                    Assert.Equal(slice * 64, (int)(sliceStart - levelStart));
            }
        }
        finally
        {
            texture.Destroy();
        }
    }
}
