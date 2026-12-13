using System.Runtime.InteropServices;
using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public sealed class Ktx2BufferViewImageTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-ktx2").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    // A .gltf with one triangle and an external image file, packed into a .glb with GltfUtility.Pack.
    // Packing moves the image into a buffer view and records its MIME type.
    private string PackModelWithImage(string imageFileName)
    {
        File.WriteAllBytes(Path.Combine(_dir, imageFileName), [1, 2, 3, 4, 5, 6, 7, 8]); // not a real image
        float[] positions = [0, 0, 0, 1, 0, 0, 0, 1, 0];
        var base64 = Convert.ToBase64String(MemoryMarshal.AsBytes(positions.AsSpan()));
        var json = $$"""
            {
              "asset": { "version": "2.0" },
              "extensionsUsed": ["KHR_texture_basisu"],
              "meshes": [{ "primitives": [{ "attributes": { "POSITION": 0 } }] }],
              "buffers": [{ "uri": "data:application/octet-stream;base64,{{base64}}", "byteLength": 36 }],
              "bufferViews": [{ "buffer": 0, "byteLength": 36 }],
              "accessors": [
                { "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3", "min": [0, 0, 0], "max": [1, 1, 0] }
              ],
              "images": [{ "uri": "{{imageFileName}}" }]
            }
            """;
        var gltfPath = Path.Combine(_dir, "model.gltf");
        File.WriteAllText(gltfPath, json);
        var glbPath = Path.Combine(_dir, "model.glb");
        GltfUtility.Pack(gltfPath, glbPath);
        return glbPath;
    }

    [Fact]
    public void Ktx2ImagePackedIntoGlb_IsNotRefusedByItsMimeType()
    {
        using var loader = new GltfLoader(PackModelWithImage("albedo.ktx2"));
        var image = loader.GltfJson.Images[0];
        Assert.NotNull(image.BufferView);
        Assert.Equal("image/ktx2", image.MimeType);

        // The image bytes are a placeholder and the native KTX library may not be installed, so the
        // decode itself is expected to fail. What must not happen is the loader refusing the MIME
        // type that Pack wrote, before it ever hands the bytes to a decoder.
        var ex = Record.Exception(() => loader.GetOrLoadImage(0));

        Assert.False(
            ex is NotSupportedException && ex.Message.Contains("MIME type 'image/ktx2'"),
            $"{ex?.GetType().Name}: {ex?.Message}"
        );
    }
}
