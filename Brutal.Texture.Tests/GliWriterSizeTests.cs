using Brutal.KtxApi;
using Brutal.TextureApi;
using Brutal.TextureApi.Gli;
using KtxTexture = Brutal.TextureApi.Ktx.KtxTexture;

namespace Brutal.Texture.Tests;

public class GliWriterSizeTests
{
    private static string TempDds() => Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}.dds");

    private static TextureDescriptor Rgb8FiveByFive(ReadOnlySpan<byte> data) =>
        new()
        {
            Data = data,
            Format = TextureFormat.R8G8B8_UNorm,
            Extent = new TexelCount3(5, 5, 1),
            LayerCount = 1,
            MipmapCount = 1,
            FaceCount = 1,
            IsCubemap = false,
        };

    [Fact]
    public void Descriptor_with_more_data_than_the_texture_holds_is_rejected()
    {
        // 5x5 RGB8 is 75 bytes in GLI. 80 bytes is what the same image takes with rows padded to 4 bytes.
        var path = TempDds();
        try
        {
            Assert.Throws<GliTextureSaveException>(() =>
                Brutal.TextureApi.Gli.Writer.SaveToFile(Rgb8FiveByFive(new byte[80]), path)
            );
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public unsafe void Row_padded_ktx1_texture_is_not_copied_past_the_gli_buffer()
    {
        // KTX version 1 pads rows to 4 bytes: 5 RGB8 texels are 15 bytes, stored in 16. Data is 80 bytes.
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
        var path = TempDds();
        try
        {
            Assert.Equal(80, texture.Data.Length);

            Assert.Throws<GliTextureSaveException>(() => TextureWriter.SaveToFile(texture, path));
        }
        finally
        {
            texture.Destroy();
            File.Delete(path);
        }
    }

    [Fact]
    public void Descriptor_with_exactly_the_right_amount_of_data_is_saved()
    {
        var data = new byte[75];
        for (var i = 0; i < data.Length; i++)
            data[i] = (byte)i;
        var path = TempDds();
        try
        {
            Brutal.TextureApi.Gli.Writer.SaveToFile(Rgb8FiveByFive(data), path);

            var loaded = Brutal.TextureApi.Gli.Loader.LoadFromFile(path);
            try
            {
                Assert.Equal(data, loaded.Data.ToArray());
            }
            finally
            {
                loaded.Destroy();
            }
        }
        finally
        {
            File.Delete(path);
        }
    }
}
