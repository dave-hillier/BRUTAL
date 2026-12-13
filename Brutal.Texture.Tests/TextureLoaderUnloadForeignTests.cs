using Brutal.KtxApi;
using Brutal.TextureApi;
using KtxTexture = Brutal.TextureApi.Ktx.KtxTexture;

namespace Brutal.Texture.Tests;

public class TextureLoaderUnloadForeignTests
{
    // A KTX texture made directly, not through TextureLoader
    private static KtxTexture CreateKtxTexture()
    {
        var createInfo = new KtxTextureCreateInfo
        {
            BaseWidth = 2,
            BaseHeight = 2,
            BaseDepth = 1,
            NumDimensions = 2,
            NumLevels = 1,
            NumLayers = 1,
            NumFaces = 1,
            IsArray = false,
            GenerateMipmaps = false,
            VkFormat = (uint)TextureFormat.R8G8B8A8_UNorm,
        };
        var result = KtxTexture2.Create(
            ref createInfo,
            KtxTextureCreateStorageEnum.TextureCreateAllocStorage,
            out var handle
        );
        Assert.Equal(KtxErrorCode.Success, result);
        return new KtxTexture(handle);
    }

    private static string WriteKtx2()
    {
        var path = Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}.ktx2");
        var texture = CreateKtxTexture();
        Assert.Equal(KtxErrorCode.Success, texture.SaveToFile(path));
        texture.Destroy();
        return path;
    }

    [Fact]
    public void Unload_of_a_texture_TextureLoader_did_not_load_throws_ArgumentException()
    {
        var texture = CreateKtxTexture();
        try
        {
            Assert.Throws<ArgumentException>(() => TextureLoader.Unload(texture));
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Unload_of_a_texture_TextureLoader_did_not_load_leaves_the_loaded_count_alone()
    {
        var texture = CreateKtxTexture();
        var before = TextureLoader.CurrentLoadedCount;
        try
        {
            Record.Exception(() => TextureLoader.Unload(texture));

            Assert.Equal(before, TextureLoader.CurrentLoadedCount);
        }
        finally
        {
            texture.Destroy();
        }
    }

    [Fact]
    public void Unload_of_a_loaded_texture_still_works_once()
    {
        var path = WriteKtx2();
        try
        {
            var before = TextureLoader.CurrentLoadedCount;
            var texture = TextureLoader.LoadFromFile(path);
            Assert.Equal(before + 1, TextureLoader.CurrentLoadedCount);

            TextureLoader.Unload(texture);
            Assert.Equal(before, TextureLoader.CurrentLoadedCount);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
