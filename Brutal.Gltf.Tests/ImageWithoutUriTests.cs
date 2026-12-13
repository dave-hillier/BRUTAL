using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public sealed class ImageWithoutUriTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-image-no-uri").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    // Malformed: an image must have either a uri or a bufferView, and this one has neither.
    private const string Json = """
        {
          "asset": { "version": "2.0" },
          "images": [{ "name": "broken" }]
        }
        """;

    [Fact]
    public void IsEmbedded_IsFalse_ForAnImageWithoutUri()
    {
        var model = GltfUtility.DeserializeModelJson(Json);

        Assert.False(model.Images[0].IsEmbedded());
    }

    [Fact]
    public void GetOrLoadImage_ReportsTheMissingUri()
    {
        var path = Path.Combine(_dir, "model.gltf");
        File.WriteAllText(path, Json);
        using var loader = new GltfLoader(path);

        var ex = Assert.Throws<InvalidOperationException>(() => loader.GetOrLoadImage(0));

        Assert.Equal("Image at index 0 has no URI or buffer view.", ex.Message);
    }
}
