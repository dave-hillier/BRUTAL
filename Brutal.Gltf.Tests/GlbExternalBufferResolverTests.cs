using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public sealed class GlbExternalBufferResolverTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-glb-resolver").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static readonly byte[] BinChunk = [1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly byte[] ExternalBytes = [9, 10, 11, 12];

    // A .glb whose buffer 0 is the GLB BIN chunk (no uri) and whose buffer 1 is the external "extra.bin".
    private string WriteGlb()
    {
        var model = GltfUtility.DeserializeModelJson(
            """
            {
              "asset": { "version": "2.0" },
              "buffers": [{ "byteLength": 8 }, { "uri": "extra.bin", "byteLength": 4 }]
            }
            """
        );
        var path = Path.Combine(_dir, "model.glb");
        model.SaveBinaryModel(BinChunk, path);
        return path;
    }

    [Fact]
    public void GlbBinChunk_IsReadFromTheFile_WhenABufferResolverIsSet()
    {
        var requested = new List<string?>();
        using var loader = new GltfLoader(WriteGlb())
        {
            ExternalResolveBuffer = uri =>
            {
                requested.Add(uri);
                return uri == "extra.bin" ? ExternalBytes : File.ReadAllBytes(Path.Combine(_dir, uri));
            },
        };

        var bin = loader.GetOrLoadBuffer(0).ToArray();
        var external = loader.GetOrLoadBuffer(1).ToArray();

        Assert.Equal(BinChunk, bin);
        Assert.Equal(ExternalBytes, external);
        // The resolver is only asked for buffers that have a URI.
        Assert.Equal(["extra.bin"], requested);
    }

    [Fact]
    public void GlbBinChunk_IsReadFromTheFile_WithoutAResolver()
    {
        using var loader = new GltfLoader(WriteGlb());

        Assert.Equal(BinChunk, loader.GetOrLoadBuffer(0).ToArray());
    }
}
