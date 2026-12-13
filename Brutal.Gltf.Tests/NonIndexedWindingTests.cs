using System.Runtime.InteropServices;
using Brutal.GltfApi;
using Brutal.Numerics;

namespace Brutal.Gltf.Tests;

public sealed class NonIndexedWindingTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("brutal-gltf-winding").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    // Two triangles drawn without an index buffer. Accessor 0 is POSITION; accessor 1 is a second
    // per-vertex attribute holding a copy of the positions, so the tests can tell whether each vertex
    // keeps its own attribute values.
    private GltfLoader LoadTwoTriangles()
    {
        float[] positions = [0, 0, 0, 1, 2, 3, 4, 5, 6, 0, 0, 1, 2, 0, 1, 0, 3, 2];
        var base64 = Convert.ToBase64String(MemoryMarshal.AsBytes(positions.AsSpan()));
        var json = $$"""
            {
              "asset": { "version": "2.0" },
              "scene": 0,
              "scenes": [{ "nodes": [0] }],
              "nodes": [{ "mesh": 0 }],
              "meshes": [{ "primitives": [{ "attributes": { "POSITION": 0, "_COPY": 1 } }] }],
              "buffers": [
                { "uri": "data:application/octet-stream;base64,{{base64}}", "byteLength": 72 },
                { "uri": "data:application/octet-stream;base64,{{base64}}", "byteLength": 72 }
              ],
              "bufferViews": [{ "buffer": 0, "byteLength": 72 }, { "buffer": 1, "byteLength": 72 }],
              "accessors": [
                { "bufferView": 0, "componentType": 5126, "count": 6, "type": "VEC3", "min": [0, 0, 0], "max": [4, 5, 6] },
                { "bufferView": 1, "componentType": 5126, "count": 6, "type": "VEC3" }
              ]
            }
            """;
        var path = Path.Combine(_dir, "triangles.gltf");
        File.WriteAllText(path, json);
        return new GltfLoader(path);
    }

    private static float3[] Positions(GltfLoader loader) =>
        MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(0)).ToArray();

    // The face normal implied by the vertex order of triangle t (counter-clockwise front faces).
    private static float3 FaceNormal(float3[] p, int t) =>
        float3.Cross(p[3 * t + 1] - p[3 * t], p[3 * t + 2] - p[3 * t]);

    [Fact]
    public void FlipZAxis_MirrorsFaceNormalsOfNonIndexedTriangles()
    {
        using var loader = LoadTwoTriangles();
        var before = Positions(loader);

        loader.FlipZAxis();

        var after = Positions(loader);
        for (var t = 0; t < 2; t++)
        {
            var n = FaceNormal(before, t);
            Assert.Equal(new float3(n.X, n.Y, -n.Z), FaceNormal(after, t));
        }
    }

    [Fact]
    public void SwapYZAxes_MirrorsFaceNormalsOfNonIndexedTriangles()
    {
        using var loader = LoadTwoTriangles();
        var before = Positions(loader);

        loader.SwapYZAxes();

        var after = Positions(loader);
        for (var t = 0; t < 2; t++)
        {
            var n = FaceNormal(before, t);
            Assert.Equal(new float3(n.X, n.Z, n.Y), FaceNormal(after, t));
        }
    }

    [Fact]
    public void FlipZAxis_KeepsEveryAttributeWithItsVertex()
    {
        using var loader = LoadTwoTriangles();

        loader.FlipZAxis();

        // _COPY is not a spatial attribute, so its values are not mirrored, but it must be reordered
        // together with POSITION.
        var positions = Positions(loader);
        var copy = MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(1));
        for (var i = 0; i < positions.Length; i++)
            Assert.Equal(new float3(positions[i].X, positions[i].Y, -positions[i].Z), copy[i]);
    }
}
