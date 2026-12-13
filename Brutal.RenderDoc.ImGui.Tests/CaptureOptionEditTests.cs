using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.RenderDocApi;

namespace Brutal.RenderDoc.ImGui.Tests;

public unsafe class CaptureOptionEditTests : IDisposable
{
    private static readonly FieldInfo ApiField = typeof(RenderDocApi.RenderDoc).GetField(
        "Api",
        BindingFlags.NonPublic | BindingFlags.Static
    )!;

    private static readonly List<(CaptureOption Option, uint Value)> Sets = [];
    private readonly RenderDocApi.RenderDocApi* _api;

    // Stands in for the renderdoc library: a native function table installed into the binding's private
    // Api pointer, with just the capture-option entries the options panel uses.
    public CaptureOptionEditTests()
    {
        _api = (RenderDocApi.RenderDocApi*)NativeMemory.AllocZeroed((nuint)sizeof(RenderDocApi.RenderDocApi));
        _api->GetCaptureOptionU32 = &GetCaptureOptionU32;
        _api->SetCaptureOptionU32 = &SetCaptureOptionU32;
        ApiField.SetValue(null, Pointer.Box(_api, typeof(RenderDocApi.RenderDocApi*)));
        Sets.Clear();
    }

    public void Dispose()
    {
        ApiField.SetValue(null, Pointer.Box(null, typeof(RenderDocApi.RenderDocApi*)));
        NativeMemory.Free(_api);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint GetCaptureOptionU32(CaptureOption option) => 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int SetCaptureOptionU32(CaptureOption option, uint value)
    {
        Sets.Add((option, value));
        return 1;
    }

    [Fact]
    public void Editing_a_uint_capture_option_sets_it()
    {
        // The options panel walks CaptureOptions by reflection and edits each uint property as an int
        var uintOptions = typeof(RenderDocApi.RenderDoc.CaptureOptions)
            .GetProperties()
            .Where(option => option.PropertyType == typeof(uint))
            .ToArray();
        Assert.Contains(uintOptions, option => option.Name == "SoftMemoryLimit");

        foreach (var option in uintOptions)
            RenderDocWindow.SetUIntOption(option, 512);

        Assert.Contains((CaptureOption.SoftMemoryLimit, 512u), Sets);
        Assert.Equal(uintOptions.Length, Sets.Count);
    }
}
