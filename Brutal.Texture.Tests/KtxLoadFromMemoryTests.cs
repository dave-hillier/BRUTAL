using Brutal.KtxApi;
using Brutal.KtxApi.Abstractions;
using Brutal.TextureApi;

namespace Brutal.Texture.Tests;

public class KtxLoadFromMemoryTests
{
    // The bytes of a 4x4 RGBA8 .ktx (version 1) file
    private static byte[] Ktx1FileBytes()
    {
        var createInfo = new KtxTextureCreateInfo
        {
            GlInternalformat = 0x8058, // GL_RGBA8
            BaseWidth = 4,
            BaseHeight = 4,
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
        try
        {
            Assert.Equal(KtxErrorCode.Success, handle.WriteToMemory(out var buffer));
            using (buffer)
                return buffer.Span.ToArray();
        }
        finally
        {
            handle.Destroy();
        }
    }

    // The bytes of a 4x4 RGBA8 .ktx2 file, optionally BasisLZ supercompressed
    private static byte[] Ktx2FileBytes(bool supercompressed)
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
            if (supercompressed)
                Assert.Equal(KtxErrorCode.Success, handle.CompressBasis(0));
            Assert.Equal(KtxErrorCode.Success, handle.WriteToMemory(out var buffer));
            using (buffer)
                return buffer.Span.ToArray();
        }
        finally
        {
            handle.Destroy();
        }
    }

    private static (TextureFormat Format, TexelCount3 Extent) LoadFromFile(byte[] bytes, string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"brutal-test-{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, bytes);
        try
        {
            var texture = TextureLoader.LoadFromFile(path);
            var result = (texture.Format, texture.Extent);
            TextureLoader.Unload(texture);
            return result;
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static (TextureFormat Format, TexelCount3 Extent) LoadFromMemory(
        byte[] bytes,
        TextureLoader.FormatType formatType
    )
    {
        var texture = TextureLoader.LoadFromMemory(bytes, formatType);
        var result = (texture.Format, texture.Extent);
        TextureLoader.Unload(texture);
        return result;
    }

    [Fact]
    public void Ktx_version_1_loads_from_memory_like_it_does_from_a_file()
    {
        var bytes = Ktx1FileBytes();

        var fromFile = LoadFromFile(bytes, ".ktx");
        Assert.Equal((TextureFormat.R8G8B8A8_UNorm, new TexelCount3(4, 4, 1)), fromFile);

        Assert.Equal(fromFile, LoadFromMemory(bytes, TextureLoader.FormatType.Ktx));
    }

    [Fact]
    public void Supercompressed_ktx2_loads_from_memory_like_it_does_from_a_file()
    {
        var bytes = Ktx2FileBytes(supercompressed: true);

        // The default load settings transcode supercompressed textures to BC7
        var fromFile = LoadFromFile(bytes, ".ktx2");
        Assert.Equal((TextureFormat.BC7_UNorm_Block, new TexelCount3(4, 4, 1)), fromFile);

        Assert.Equal(fromFile, LoadFromMemory(bytes, TextureLoader.FormatType.Ktx2));
    }

    [Fact]
    public void Plain_ktx2_still_loads_from_memory()
    {
        var bytes = Ktx2FileBytes(supercompressed: false);

        Assert.Equal(
            (TextureFormat.R8G8B8A8_UNorm, new TexelCount3(4, 4, 1)),
            LoadFromMemory(bytes, TextureLoader.FormatType.Ktx2)
        );
    }

    [Fact]
    public void Garbage_still_fails_with_a_KtxTextureException()
    {
        Assert.Throws<Brutal.TextureApi.Ktx.KtxTextureException>(() =>
            Brutal.TextureApi.Ktx.Loader.LoadFromMemory(new byte[64])
        );
    }
}
