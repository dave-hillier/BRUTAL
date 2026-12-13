using Brutal.Collections;
using Brutal.Numerics;

namespace Brutal.Render.Mesh.Tests;

public class Tangents16BitIndexTests
{
    private static ProcGenMesh NewPlane<TIndex>()
        where TIndex : unmanaged
    {
        var mesh = new ProcGenMesh(
            new NativeStrideList(ByteSize.Of<float3>()),
            new NativeStrideList(ByteSize.Of<TIndex>()),
            new NativeStrideList(ByteSize.Of<float3>()),
            new NativeStrideList(ByteSize.Of<float2>())
        );
        ProcGenMeshLibrary.GeneratePlane(mesh, float3.Zero, float3.UnitZ, 2, 3);
        return mesh;
    }

    private static float4[] Tangents(in ProcGenMesh mesh)
    {
        var tangents = new NativeStrideList(ByteSize.Of<float4>());
        ProcGenMeshLibrary.CalculateTangents(mesh, tangents);
        return tangents.ToSpan<float4>().ToArray();
    }

    [Fact]
    public void CalculateTangents_GivesTheSameResultFor16BitAnd32BitIndices()
    {
        var expected = Tangents(NewPlane<uint>());

        var actual = Tangents(NewPlane<ushort>());

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void CalculateTangents_With32BitIndices_GivesUnitTangents()
    {
        var tangents = Tangents(NewPlane<uint>());

        Assert.NotEmpty(tangents);
        foreach (var t in tangents)
            Assert.Equal(1f, new float3(t.X, t.Y, t.Z).Length(), 3);
    }
}
