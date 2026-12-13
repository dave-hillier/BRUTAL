using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public class PackImageMimeTypeTests
{
    private static readonly byte[] BufferBytes = [1, 2, 3, 4];
    private static readonly byte[] ImageBytes = [5, 6, 7, 8, 9];

    private static GltfApi.Gltf ModelWithImage(string imageJson) =>
        GltfUtility.DeserializeModelJson(
            $$"""
            {
              "asset": { "version": "2.0" },
              "buffers": [{ "uri": "data.bin", "byteLength": 4 }],
              "bufferViews": [{ "buffer": 0, "byteLength": 4 }],
              "images": [{{imageJson}}]
            }
            """
        );

    private static void Pack(GltfApi.Gltf model)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        model.SaveBinaryModelPacked(writer, [BufferBytes], _ => ImageBytes);
    }

    // The URI is an opaque key for the image resolver (an asset id, a URL with a query string, ...),
    // so the file declares the MIME type explicitly.
    [Theory]
    [InlineData("textures/albedo")]
    [InlineData("https://example.com/albedo.png?v=2")]
    public void Pack_UsesDeclaredMimeType_WhenUriHasNoKnownExtension(string uri)
    {
        var model = ModelWithImage($$"""{ "uri": "{{uri}}", "mimeType": "image/png" }""");

        Pack(model);

        Assert.Equal("image/png", model.Images[0].MimeType);
        Assert.NotNull(model.Images[0].BufferView);
    }

    [Fact]
    public void Pack_DerivesMimeTypeFromUri_WhenNoneIsDeclared()
    {
        var model = ModelWithImage("""{ "uri": "albedo.jpg" }""");

        Pack(model);

        Assert.Equal("image/jpeg", model.Images[0].MimeType);
    }

    [Fact]
    public void Pack_StillThrows_WhenMimeTypeCannotBeDetermined()
    {
        var model = ModelWithImage("""{ "uri": "textures/albedo" }""");

        Assert.Throws<NotSupportedException>(() => Pack(model));
    }
}
