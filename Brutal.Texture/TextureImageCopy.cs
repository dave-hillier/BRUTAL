namespace Brutal.TextureApi;

/// <summary>
/// Copies texel data between two textures that describe the same images but may lay them out differently.
/// </summary>
/// <remarks>
/// ITexture.Data cannot be copied from one texture type to another as one block. KTX version 2 stores the
/// smallest mip level first and may pad between levels, GLI stores the largest level first, and KTX version 1
/// pads rows to 4 bytes. Copying image by image, and row by row where rows are padded, does not depend on
/// the layout.
/// </remarks>
internal static class TextureImageCopy
{
    /// <summary>
    /// Copies every image of <paramref name="source"/> into the matching image of
    /// <paramref name="destination"/>. Both textures must have the same format, extent and image counts.
    /// </summary>
    /// <exception cref="TextureException">Thrown if an image does not hold the same rows in both textures</exception>
    public static void CopyImages(ITexture source, ITexture destination)
    {
        for (var level = 0; level < source.LevelCount; level++)
        {
            var sourceRowPitch = (int)source.RowPitch(level);
            var destinationRowPitch = (int)destination.RowPitch(level);

            // The third image index is the face of a cubemap or the depth slice of a 3D texture
            var faceOrSliceCount = source.Is3d ? source.Extent(level).Z : source.FaceCount;

            for (var layer = 0; layer < source.LayerCount; layer++)
            for (var faceOrSlice = 0; faceOrSlice < faceOrSliceCount; faceOrSlice++)
            {
                if (
                    !TryCopyRows(
                        source.ImageData(level, layer, faceOrSlice),
                        sourceRowPitch,
                        destination.ImageData(level, layer, faceOrSlice),
                        destinationRowPitch,
                        out var reason
                    )
                )
                    throw new TextureException(
                        $"Cannot copy image level:{level} layer:{layer} faceOrSlice:{faceOrSlice}. {reason}"
                    );
            }
        }
    }

    /// <summary>
    /// Copies one image. If the two images are not the same size, their rows are taken to be padded to a
    /// different pitch and are copied one at a time, leaving the padding out.
    /// </summary>
    /// <returns>false, with a reason, if the two images cannot hold the same rows</returns>
    public static bool TryCopyRows(
        ReadOnlySpan<byte> source,
        int sourceRowPitch,
        Span<byte> destination,
        int destinationRowPitch,
        out string reason
    )
    {
        reason = string.Empty;
        if (source.Length == destination.Length)
        {
            source.CopyTo(destination);
            return true;
        }

        var description =
            $"source: {source.Length} bytes in rows of {sourceRowPitch}, destination: {destination.Length} bytes in rows of {destinationRowPitch}";

        if (sourceRowPitch <= 0 || destinationRowPitch <= 0 || source.Length % sourceRowPitch != 0)
        {
            reason = $"Size mismatch. {description}";
            return false;
        }

        var rowCount = source.Length / sourceRowPitch;
        if (destination.Length != rowCount * destinationRowPitch)
        {
            reason = $"Row count mismatch. {description}";
            return false;
        }

        // The shorter pitch is the one without padding, so it is the number of bytes that hold texels
        var rowBytes = Math.Min(sourceRowPitch, destinationRowPitch);
        for (var row = 0; row < rowCount; row++)
            source.Slice(row * sourceRowPitch, rowBytes).CopyTo(destination.Slice(row * destinationRowPitch, rowBytes));
        return true;
    }
}
