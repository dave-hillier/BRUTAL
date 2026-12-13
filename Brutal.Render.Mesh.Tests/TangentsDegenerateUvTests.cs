using Brutal.Collections;
using Brutal.Numerics;

namespace Brutal.Render.Mesh.Tests;

public class TangentsDegenerateUvTests
{
    private static ProcGenMesh NewIndexedMesh() =>
        new(
            new NativeStrideList(ByteSize.Of<float3>()),
            new NativeStrideList(ByteSize.Of<uint>()),
            new NativeStrideList(ByteSize.Of<float3>()),
            new NativeStrideList(ByteSize.Of<float2>())
        );

    private static void AssertUnitTangentsPerpendicularToNormals(in ProcGenMesh mesh, NativeStrideList tangents)
    {
        var normals = mesh.OutNormals!.ToSpan<float3>();
        var result = tangents.ToSpan<float4>();
        Assert.Equal(normals.Length, result.Length);
        for (var i = 0; i < result.Length; i++)
        {
            var tangent = new float3(result[i].X, result[i].Y, result[i].Z);
            Assert.Equal(1f, tangent.Length(), 3);
            Assert.Equal(0f, float3.Dot(tangent, normals[i]), 3);
            Assert.True(result[i].W is 1f or -1f, $"handedness was {result[i].W}");
        }
    }

    // AddTriangle gives all three vertices the UV (0, 0), so the triangle has no UV direction.
    [Fact]
    public void CalculateTangents_WorksForAMeshBuiltWithAddTriangle()
    {
        var mesh = NewIndexedMesh();
        ProcGenMeshLibrary.AddTriangle(mesh, new float3(0, 0, 0), new float3(1, 0, 0), new float3(0, 1, 0));
        var tangents = new NativeStrideList(ByteSize.Of<float4>());

        ProcGenMeshLibrary.CalculateTangents(mesh, tangents);

        AssertUnitTangentsPerpendicularToNormals(mesh, tangents);
    }

    // The same failure through the span overload: a vertex that no triangle uses accumulates no tangent.
    [Fact]
    public void CalculateTangents_WorksWhenAVertexIsNotUsedByAnyTriangle()
    {
        var mesh = NewIndexedMesh();
        mesh.OutPositions.AddRange<float3>([new(0, 0, 0), new(1, 0, 0), new(0, 0, 1), new(5, 5, 5)]);
        mesh.OutNormals!.AddRange<float3>([float3.UnitY, float3.UnitY, float3.UnitY, float3.UnitY]);
        mesh.OutUVs!.AddRange<float2>([new(0, 0), new(1, 0), new(0, 1), new(0, 0)]);
        mesh.OutIndices!.AddRange<uint>([0, 1, 2]);
        var tangents = new NativeStrideList(ByteSize.Of<float4>());

        ProcGenMeshLibrary.CalculateTangents(mesh, tangents);

        AssertUnitTangentsPerpendicularToNormals(mesh, tangents);
    }
}
