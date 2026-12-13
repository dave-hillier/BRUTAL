using System.Text;
using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public sealed class SaveGlbToStreamTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-save-stream").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private const string Json = """
        {
          "asset": { "version": "2.0" },
          "buffers": [{ "uri": "data:application/octet-stream;base64,AQIDBA==", "byteLength": 4 }],
          "bufferViews": [{ "buffer": 0, "byteLength": 4 }]
        }
        """;

    private GltfLoader Load()
    {
        var path = Path.Combine(_dir, "model.gltf");
        File.WriteAllText(path, Json);
        return new GltfLoader(path);
    }

    // The caller created the stream and still owns it: it must be able to rewind and read what was
    // written, or append more data after it.
    private static void AssertStillOpenAndHoldsGlb(MemoryStream stream)
    {
        Assert.True(stream.CanRead, "the stream was closed");
        stream.Position = 0;
        var magic = new byte[4];
        stream.ReadExactly(magic);
        Assert.Equal("glTF", Encoding.ASCII.GetString(magic));
    }

    [Fact]
    public void SaveAsGlb_LeavesTheCallersStreamOpen()
    {
        using var loader = Load();
        var stream = new MemoryStream();

        loader.SaveAsGlb(stream);

        AssertStillOpenAndHoldsGlb(stream);
    }

    [Fact]
    public void SaveBinaryModel_LeavesTheCallersStreamOpen()
    {
        var model = GltfUtility.DeserializeModelJson("""{ "asset": { "version": "2.0" }, "buffers": [{ "byteLength": 4 }] }""");
        var stream = new MemoryStream();

        model.SaveBinaryModel([1, 2, 3, 4], stream);

        AssertStillOpenAndHoldsGlb(stream);
    }

    // The .gltf counterpart already behaves this way.
    [Fact]
    public void SaveAsGltf_LeavesTheCallersStreamOpen()
    {
        using var loader = Load();
        var stream = new MemoryStream();

        loader.SaveAsGltf(stream);

        Assert.True(stream.CanRead);
        stream.Position = 0;
        Assert.Equal((byte)'{', (byte)stream.ReadByte());
    }
}
