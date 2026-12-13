using System.Runtime.CompilerServices;
using Brutal.GlfwApi;

namespace Brutal.Glfw.Tests;

// A real GlfwWindow needs a display, and GLFW has no way to inject typed characters, so these tests
// call the internal methods that the native character callbacks forward to (RaiseChar and
// RaiseCharMods) on a window object that has no native window behind it.
public class GlfwWindowCharCallbackTests
{
    private const uint GrinningFace = 0x1F600; // above U+FFFF, as emoji and many CJK characters are

    private static GlfwWindow WindowWithoutNativeHandle() =>
        (GlfwWindow)RuntimeHelpers.GetUninitializedObject(typeof(GlfwWindow));

    [Fact]
    public void OnChar_ReceivesTheWholeCodePoint()
    {
        var window = WindowWithoutNativeHandle();
        uint? received = null;
        window.OnChar += (_, codepoint) => received = codepoint;

        window.RaiseChar(GrinningFace);

        Assert.Equal(GrinningFace, received);
    }

    [Fact]
    public void OnCharMods_ReceivesTheWholeCodePoint()
    {
        var window = WindowWithoutNativeHandle();
        uint? received = null;
        window.OnCharMods += (_, codepoint, _) => received = codepoint;

        window.RaiseCharMods(GrinningFace, 0);

        Assert.Equal(GrinningFace, received);
    }
}
