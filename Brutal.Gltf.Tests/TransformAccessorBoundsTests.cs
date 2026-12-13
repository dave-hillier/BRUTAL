using System.Runtime.InteropServices;
using Brutal.GltfApi;
using Brutal.Numerics;

namespace Brutal.Gltf.Tests;

public sealed class TransformAccessorBoundsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-bounds").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    // One triangle (0,0,0) (1,2,3) (4,5,6) with the POSITION min/max the glTF spec requires.
    private GltfLoader LoadTriangle()
    {
        float[] positions = [0, 0, 0, 1, 2, 3, 4, 5, 6];
        var base64 = Convert.ToBase64String(MemoryMarshal.AsBytes(positions.AsSpan()));
        var json = $$"""
            {
              "asset": { "version": "2.0" },
              "scene": 0,
              "scenes": [{ "nodes": [0] }],
              "nodes": [{ "mesh": 0 }],
              "meshes": [{ "primitives": [{ "attributes": { "POSITION": 0 } }] }],
              "buffers": [{ "uri": "data:application/octet-stream;base64,{{base64}}", "byteLength": 36 }],
              "bufferViews": [{ "buffer": 0, "byteLength": 36 }],
              "accessors": [
                { "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3", "min": [0, 0, 0], "max": [4, 5, 6] }
              ]
            }
            """;
        var path = Path.Combine(_dir, "triangle.gltf");
        File.WriteAllText(path, json);
        return new GltfLoader(path);
    }

    // Asserts that the accessor's declared min/max equal the real bounds of its data.
    private static void AssertBoundsMatchData(GltfLoader loader)
    {
        var positions = MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(0));
        var min = positions[0];
        var max = positions[0];
        foreach (var p in positions)
        {
            min = float3.Min(min, p);
            max = float3.Max(max, p);
        }

        var accessor = loader.GltfJson.Accessors[0];
        Assert.Equal(new[] { min.X, min.Y, min.Z }, accessor.Min);
        Assert.Equal(new[] { max.X, max.Y, max.Z }, accessor.Max);
    }

    [Fact]
    public void FlipZAxis_UpdatesPositionMinMax()
    {
        using var loader = LoadTriangle();
        loader.FlipZAxis();
        AssertBoundsMatchData(loader);
    }

    [Fact]
    public void SwapYZAxes_UpdatesPositionMinMax()
    {
        using var loader = LoadTriangle();
        loader.SwapYZAxes();
        AssertBoundsMatchData(loader);
    }

    [Fact]
    public void Scale_UpdatesPositionMinMax()
    {
        using var loader = LoadTriangle();
        loader.Scale(10);
        AssertBoundsMatchData(loader);
    }

    [Fact]
    public void NegativeScale_UpdatesPositionMinMax()
    {
        using var loader = LoadTriangle();
        loader.Scale(-2);
        AssertBoundsMatchData(loader);
    }
}
