using Brutal.Collections;
using Brutal.Numerics;

namespace Brutal.Render.Mesh.Tests;

public class DiskFlipUvTests
{
    private static readonly float3 Origin = new(5, 5, 5);

    private static (float3[] Positions, float2[] Uvs) Disk(bool flip)
    {
        var mesh = new ProcGenMesh(
            new NativeStrideList(ByteSize.Of<float3>()),
            null,
            null,
            new NativeStrideList(ByteSize.Of<float2>())
        );
        ProcGenMeshLibrary.GenerateDisk(mesh, Origin, float3.UnitZ, 1, 4, flip);
        return (mesh.OutPositions.ToSpan<float3>().ToArray(), mesh.OutUVs!.ToSpan<float2>().ToArray());
    }

    // Flipping changes the order of the vertices in each triangle, not where the texture sits: a
    // vertex at a given position has the same UV in the flipped and the unflipped disk.
    [Fact]
    public void GenerateDisk_Flipped_GivesEachVertexTheSameUvAsUnflipped()
    {
        var plain = Disk(flip: false);
        var uvAt = new Dictionary<float3, float2>();
        for (var i = 0; i < plain.Positions.Length; i++)
            uvAt[plain.Positions[i]] = plain.Uvs[i];

        var flipped = Disk(flip: true);

        Assert.Equal(plain.Positions.Length, flipped.Positions.Length);
        for (var i = 0; i < flipped.Positions.Length; i++)
        {
            var expected = uvAt[flipped.Positions[i]];
            Assert.Equal(expected.X, flipped.Uvs[i].X, 4);
            Assert.Equal(expected.Y, flipped.Uvs[i].Y, 4);
        }
    }

    [Fact]
    public void GenerateDisk_Flipped_PutsTheCentreUvOnTheCentreVertex()
    {
        var (positions, uvs) = Disk(flip: true);

        for (var i = 0; i < positions.Length; i++)
            Assert.Equal(positions[i] == Origin, uvs[i] == new float2(0.5f, 0.5f));
    }

    [Fact]
    public void GenerateDisk_Unflipped_PutsTheCentreUvOnTheCentreVertex()
    {
        var (positions, uvs) = Disk(flip: false);

        for (var i = 0; i < positions.Length; i++)
            Assert.Equal(positions[i] == Origin, uvs[i] == new float2(0.5f, 0.5f));
    }
}
