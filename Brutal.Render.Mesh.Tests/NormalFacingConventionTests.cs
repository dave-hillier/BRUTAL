using Brutal.Collections;
using Brutal.Numerics;

namespace Brutal.Render.Mesh.Tests;

public class NormalFacingConventionTests
{
    private static ProcGenMesh NewMesh() =>
        new(
            new NativeStrideList(ByteSize.Of<float3>()),
            null,
            new NativeStrideList(ByteSize.Of<float3>()),
            null
        );

    // Which side of its triangles a mesh's stored normals are on, relative to the vertex order:
    // +1 if every normal points the way cross(p1 - p0, p2 - p0) does (the side from which the
    // vertices appear counter-clockwise), -1 if every normal points the other way.
    private static int NormalSide(Action<ProcGenMesh> build)
    {
        var mesh = NewMesh();
        build(mesh);
        var p = mesh.OutPositions.ToSpan<float3>();
        var n = mesh.OutNormals!.ToSpan<float3>();

        var same = 0;
        var opposite = 0;
        for (var i = 0; i + 2 < p.Length; i += 3)
        {
            var face = float3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]);
            if (face.Length() < 1e-5f)
                continue; // zero-area triangles at a sphere's poles
            var d = float3.Dot(face, n[i] + n[i + 1] + n[i + 2]);
            if (d > 0)
                same++;
            else if (d < 0)
                opposite++;
        }

        Assert.True(same == 0 || opposite == 0, $"mesh mixes both sides: {same} one way, {opposite} the other");
        Assert.True(same + opposite > 0, "no usable triangles");
        return same > 0 ? 1 : -1;
    }

    private static int GeneratorSide()
    {
        var plane = NormalSide(m => ProcGenMeshLibrary.GeneratePlane(m, float3.Zero, float3.UnitZ, 2, 2));
        var cube = NormalSide(m => ProcGenMeshLibrary.GenerateCube(m, float3.Zero, 2, 2));
        var sphere = NormalSide(m => ProcGenMeshLibrary.GenerateSphere(m, float3.Zero, 1, 8));
        var disk = NormalSide(m => ProcGenMeshLibrary.GenerateDisk(m, float3.Zero, float3.UnitZ, 1, 8));

        // The shape generators agree with each other
        Assert.Equal(plane, cube);
        Assert.Equal(plane, sphere);
        Assert.Equal(plane, disk);
        return plane;
    }

    [Fact]
    public void AddTriangle_NormalIsOnTheSameSideAsTheGeneratorsPutTheirs()
    {
        var triangle = NormalSide(m =>
            ProcGenMeshLibrary.AddTriangle(m, new float3(0, 0, 0), new float3(1, 0, 0), new float3(1, 1, 0))
        );

        Assert.Equal(GeneratorSide(), triangle);
    }

    [Fact]
    public void AddQuad_NormalIsOnTheSameSideAsTheGeneratorsPutTheirs()
    {
        var quad = NormalSide(m =>
            ProcGenMeshLibrary.AddQuad(
                m,
                new float3(0, 0, 0),
                new float3(1, 0, 0),
                new float3(1, 1, 0),
                new float3(0, 1, 0)
            )
        );

        Assert.Equal(GeneratorSide(), quad);
    }
}
