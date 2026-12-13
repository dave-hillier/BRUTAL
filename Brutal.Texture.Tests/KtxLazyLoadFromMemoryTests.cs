using Brutal.KtxApi;
using Brutal.TextureApi;

namespace Brutal.Texture.Tests;

public class KtxLazyLoadFromMemoryTests
{
    // The bytes of a 4x4 RGBA8 .ktx2 file whose 64 bytes of image data are all 0xAA
    private static byte[] Ktx2FileBytes()
    {
        var createInfo = new KtxTextureCreateInfo
        {
            BaseWidth = 4,
            BaseHeight = 4,
            BaseDepth = 1,
            NumDimensions = 2,
            NumLevels = 1,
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
        try
        {
            unsafe
            {
                new Span<byte>(handle.GetData(), (int)handle.GetDataSize()).Fill(0xAA);
            }
            Assert.Equal(KtxErrorCode.Success, handle.WriteToMemory(out var buffer));
            using (buffer)
                return buffer.Span.ToArray();
        }
        finally
        {
            handle.Destroy();
        }
    }

    [Fact]
    public void Lazily_loaded_texture_does_not_read_the_callers_buffer_after_the_load_call()
    {
        var bytes = Ktx2FileBytes();

        var texture = Brutal.TextureApi.Ktx.Loader.LoadFromMemory(
            bytes,
            new Brutal.TextureApi.Ktx.Loader.LoadSettings { LazyLoad = true }
        );
        try
        {
            // LoadFromMemory takes a span, which is only pinned while the call runs. Afterwards the garbage
            // collector is free to move or reuse the array. Overwriting it here stands in for that, so the
            // test is deterministic.
            Array.Fill(bytes, (byte)0x11);

            var image = texture.ImageData(0, 0, 0).ToArray();

            Assert.Equal(64, image.Length);
            Assert.All(image, value => Assert.Equal(0xAA, value));
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Eagerly_loaded_texture_keeps_its_own_copy_of_the_image_data()
    {
        var bytes = Ktx2FileBytes();

        var texture = Brutal.TextureApi.Ktx.Loader.LoadFromMemory(bytes);
        try
        {
            Array.Fill(bytes, (byte)0x11);

            Assert.All(texture.ImageData(0, 0, 0).ToArray(), value => Assert.Equal(0xAA, value));
        }
        finally
        {
            texture.Destroy();
        }
    }
}
