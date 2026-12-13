namespace Brutal.TextureApi.Gli;

public static partial class Writer
{
    public static void SaveToFile(ITexture texture, string filePath)
    {
        if (texture is GliTexture gliTexture)
        {
            SaveToFileImpl(gliTexture, filePath);
            return;
        }

        SaveToFile(
            new TextureDescriptor
            {
                Data = texture.Data,
                Extent = texture.Extent,
                Format = texture.Format,
                LayerCount = texture.LayerCount,
                FaceCount = texture.FaceCount,
                MipmapCount = texture.LevelCount,
                IsCubemap = texture.IsCubemap,
            },
            filePath
        );
    }

    public static void SaveToFile(TextureDescriptor descriptor, string filePath)
    {
        var gliTarget = GliConversionUtils.GetTarget(descriptor.Extent, descriptor.LayerCount, descriptor.IsCubemap);

        using var gliNative = new GliApi.Gli.Texture(
            gliTarget,
            descriptor.Format.ToGliFormat(),
            new(descriptor.Extent.X, descriptor.Extent.Y, descriptor.Extent.Z),
            descriptor.LayerCount,
            descriptor.FaceCount,
            descriptor.MipmapCount,
            GliApi.Gli.Swizzles.Identity
        );

        // The data is copied as one block, so it has to be exactly what GLI allocated for this texture.
        // Row-padded or otherwise differently laid out data must not be copied past the native buffer.
        if (descriptor.Data.Length != gliNative.Size)
            throw new GliTextureSaveException(
                $"Size mismatch. Gli allocated {gliNative.Size} bytes but the save data had {descriptor.Data.Length}"
            );

        unsafe
        {
            descriptor.Data.CopyTo(new Span<byte>(gliNative.Data, (int)gliNative.Size));
        }

        SaveToFileImpl(gliNative, filePath);
    }

    private static void SaveToFileImpl(GliApi.Gli.Texture texture, string filePath)
    {
        var result = texture.Save(filePath);

        if (!result)
        {
            throw new GliTextureSaveException($"Failed to save texture to file at path: \"{filePath}\".");
        }
    }
}
