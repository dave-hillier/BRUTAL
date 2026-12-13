using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.RenderDocApi;

namespace Brutal.RenderDoc.Tests;

/// <summary>
/// Stands in for the renderdoc library: a native function table installed into the binding's private
/// Api pointer, so the binding's own code runs without RenderDoc being present.
/// </summary>
internal static unsafe class FakeRenderDocApi
{
    public static byte[] CapturePath = [];
    public static uint ReportedPathLength;
    public static int BytesWrittenToFilename;

    private static readonly FieldInfo ApiField = typeof(RenderDocApi.RenderDoc).GetField(
        "Api",
        BindingFlags.NonPublic | BindingFlags.Static
    )!;

    public static void Install()
    {
        var api = (RenderDocApi.RenderDocApi*)NativeMemory.AllocZeroed((nuint)sizeof(RenderDocApi.RenderDocApi));
        api->GetCapture = &GetCapture;
        ApiField.SetValue(null, Pointer.Box(api, typeof(RenderDocApi.RenderDocApi*)));

        ReportedPathLength = 0;
        BytesWrittenToFilename = 0;
    }

    public static void Uninstall()
    {
        var api = Pointer.Unbox(ApiField.GetValue(null)!);
        ApiField.SetValue(null, Pointer.Box(null, typeof(RenderDocApi.RenderDocApi*)));
        NativeMemory.Free(api);
    }

    // What renderdoc's GetCapture does (renderdoc/replay/app_api.cpp): pathlength is the path's
    // length plus its terminator, and filename is filled with that many bytes, terminator included.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static Bool32 GetCapture(uint idx, byte* filename, uint* pathlength, ulong* timestamp)
    {
        if (filename != null)
        {
            CapturePath.CopyTo(new Span<byte>(filename, CapturePath.Length));
            filename[CapturePath.Length] = 0;
            BytesWrittenToFilename = CapturePath.Length + 1;
        }

        if (pathlength != null)
        {
            *pathlength = (uint)CapturePath.Length + 1;
            ReportedPathLength = *pathlength;
        }

        if (timestamp != null)
            *timestamp = 1_700_000_000;

        return new Bool32(true);
    }
}
