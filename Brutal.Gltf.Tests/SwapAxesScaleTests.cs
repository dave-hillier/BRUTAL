using System.Runtime.InteropServices;
using Brutal.GltfApi;
using Brutal.Numerics;

namespace Brutal.Gltf.Tests;

public sealed class SwapAxesScaleTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-swap-scale").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static string B64(float[] data) => Convert.ToBase64String(MemoryMarshal.AsBytes(data.AsSpan()));

    private GltfLoader Load(string json)
    {
        var path = Path.Combine(_dir, "model.gltf");
        File.WriteAllText(path, json);
        return new GltfLoader(path);
    }

    // One triangle (0,0,0) (1,2,3) (4,5,6) on a node with scale (1,2,3), plus a two-key scale animation.
    private static string Json()
    {
        float[] positions = [0, 0, 0, 1, 2, 3, 4, 5, 6];
        float[] times = [0, 1];
        float[] scales = [1, 2, 3, 4, 5, 6];
        return $$"""
            {
              "asset": { "version": "2.0" },
              "scene": 0,
              "scenes": [{ "nodes": [0] }],
              "nodes": [{ "mesh": 0, "scale": [1, 2, 3] }],
              "meshes": [{ "primitives": [{ "attributes": { "POSITION": 0 } }] }],
              "buffers": [
                { "uri": "data:application/octet-stream;base64,{{B64(positions)}}", "byteLength": 36 },
                { "uri": "data:application/octet-stream;base64,{{B64(times)}}", "byteLength": 8 },
                { "uri": "data:application/octet-stream;base64,{{B64(scales)}}", "byteLength": 24 }
              ],
              "bufferViews": [
                { "buffer": 0, "byteLength": 36 },
                { "buffer": 1, "byteLength": 8 },
                { "buffer": 2, "byteLength": 24 }
              ],
              "accessors": [
                { "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3", "min": [0, 0, 0], "max": [4, 5, 6] },
                { "bufferView": 1, "componentType": 5126, "count": 2, "type": "SCALAR", "min": [0], "max": [1] },
                { "bufferView": 2, "componentType": 5126, "count": 2, "type": "VEC3" }
              ],
              "animations": [{
                "channels": [{ "sampler": 0, "target": { "node": 0, "path": "scale" } }],
                "samplers": [{ "input": 1, "output": 2 }]
              }]
            }
            """;
    }

    private static float3 WorldPositionOfVertex1(GltfLoader loader) =>
        loader.GltfJson.Nodes[0].Scale * MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(0))[1];

    [Fact]
    public void SwapYZAxes_SwapsNodeScale()
    {
        using var loader = Load(Json());
        var before = WorldPositionOfVertex1(loader); // (1,2,3) scaled by (1,2,3) = (1,4,9)

        loader.SwapYZAxes();

        Assert.Equal(new float3(1, 3, 2), loader.GltfJson.Nodes[0].Scale);
        Assert.Equal(new float3(before.X, before.Z, before.Y), WorldPositionOfVertex1(loader));
    }

    [Fact]
    public void SwapXYAxes_SwapsNodeScale()
    {
        using var loader = Load(Json());
        loader.SwapXYAxes();
        Assert.Equal(new float3(2, 1, 3), loader.GltfJson.Nodes[0].Scale);
    }

    [Fact]
    public void SwapXZAxes_SwapsNodeScale()
    {
        using var loader = Load(Json());
        loader.SwapXZAxes();
        Assert.Equal(new float3(3, 2, 1), loader.GltfJson.Nodes[0].Scale);
    }

    [Fact]
    public void SwapYZAxes_SwapsScaleAnimationKeys()
    {
        using var loader = Load(Json());

        loader.SwapYZAxes();

        var keys = MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(2));
        Assert.Equal(new float3(1, 3, 2), keys[0]);
        Assert.Equal(new float3(4, 6, 5), keys[1]);
    }
}
