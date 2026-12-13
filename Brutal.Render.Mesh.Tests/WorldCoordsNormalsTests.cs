using Brutal.Collections;
using Brutal.Numerics;

namespace Brutal.Render.Mesh.Tests;

public class WorldCoordsNormalsTests
{
    private static ProcGenMesh NewMesh() =>
        new(
            new NativeStrideList(ByteSize.Of<float3>()),
            null,
            new NativeStrideList(ByteSize.Of<float3>()),
            null
        );

    // A single quad tilted 45 degrees about the X axis, so its normal has equal Y and Z parts.
    private static ProcGenMesh NewTiltedPlane()
    {
        var mesh = NewMesh();
        ProcGenMeshLibrary.GeneratePlane(
            mesh,
            float3.Zero,
            float3.UnitX,
            float3.Normalize(new float3(0, 1, -1)),
            2,
            1
        );
        return mesh;
    }

    // Cosine of the angle between the first triangle's face direction and its first stored normal:
    // +1 or -1 when the stored normal is perpendicular to the surface.
    private static float FaceVersusStoredNormal(in ProcGenMesh mesh)
    {
        var p = mesh.OutPositions.ToSpan<float3>();
        var n = mesh.OutNormals!.ToSpan<float3>();
        var face = float3.Normalize(float3.Cross(p[1] - p[0], p[2] - p[0]));
        return float3.Dot(face, float3.Normalize(n[0]));
    }

    private static void AssertNormalsAreUnitLength(in ProcGenMesh mesh)
    {
        foreach (var n in mesh.OutNormals!.ToSpan<float3>())
            Assert.Equal(1f, n.Length(), 3);
    }

    [Fact]
    public void ScaleWorldCoords_UniformScale_KeepsNormalsUnitLength()
    {
        var mesh = NewMesh();
        ProcGenMeshLibrary.GenerateSphere(mesh, float3.Zero, 1, 8);
        var before = mesh.OutNormals!.ToSpan<float3>().ToArray();

        ProcGenMeshLibrary.ScaleWorldCoords(mesh, new float3(2, 2, 2));

        var after = mesh.OutNormals!.ToSpan<float3>();
        for (var i = 0; i < before.Length; i++)
        {
            Assert.Equal(before[i].X, after[i].X, 3);
            Assert.Equal(before[i].Y, after[i].Y, 3);
            Assert.Equal(before[i].Z, after[i].Z, 3);
        }
    }

    [Fact]
    public void ScaleWorldCoords_NonUniformScale_KeepsNormalsPerpendicularToTheSurface()
    {
        var mesh = NewTiltedPlane();
        var before = FaceVersusStoredNormal(mesh);
        Assert.Equal(1f, MathF.Abs(before), 3);

        ProcGenMeshLibrary.ScaleWorldCoords(mesh, new float3(1, 0.1f, 1));

        Assert.Equal(before, FaceVersusStoredNormal(mesh), 3);
        AssertNormalsAreUnitLength(mesh);
    }

    [Fact]
    public void TransformWorldCoords_NonUniformScale_KeepsNormalsPerpendicularToTheSurface()
    {
        var mesh = NewTiltedPlane();
        var before = FaceVersusStoredNormal(mesh);

        ProcGenMeshLibrary.TransformWorldCoords(mesh, float4x4.CreateScale(1, 0.1f, 1));

        Assert.Equal(before, FaceVersusStoredNormal(mesh), 3);
        AssertNormalsAreUnitLength(mesh);
    }

    // Already correct before the fix; guards the direction of mirrored and rotated normals.
    [Fact]
    public void ScaleWorldCoords_Mirror_MirrorsNormals()
    {
        var mesh = NewTiltedPlane();
        var before = mesh.OutNormals!.ToSpan<float3>()[0];

        ProcGenMeshLibrary.ScaleWorldCoords(mesh, new float3(1, -1, 1));

        var after = mesh.OutNormals!.ToSpan<float3>()[0];
        Assert.Equal(before.X, after.X, 3);
        Assert.Equal(-before.Y, after.Y, 3);
        Assert.Equal(before.Z, after.Z, 3);
    }

    [Fact]
    public void TransformWorldCoords_RotationAndTranslation_RotatesNormals()
    {
        var mesh = NewTiltedPlane();
        var before = mesh.OutNormals!.ToSpan<float3>()[0];
        var matrix = float4x4.CreateRotationX(0.5f) * float4x4.CreateTranslation(3, 4, 5);

        ProcGenMeshLibrary.TransformWorldCoords(mesh, matrix);

        var expected = float3.TransformNormal(before, matrix);
        var after = mesh.OutNormals!.ToSpan<float3>()[0];
        Assert.Equal(expected.X, after.X, 3);
        Assert.Equal(expected.Y, after.Y, 3);
        Assert.Equal(expected.Z, after.Z, 3);
    }
}
