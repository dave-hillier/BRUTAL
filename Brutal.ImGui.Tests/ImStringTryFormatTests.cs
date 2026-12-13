using Brutal.ImGuiApi;

namespace Brutal.ImGui.Tests;

public class ImStringTryFormatTests
{
    [Fact]
    public void TryFormat_Utf16_ReturnsTrueWhenTextFits()
    {
        ImString text = "hello"u8;
        var destination = new char[64];

        var ok = text.TryFormat(destination.AsSpan(), out int charsWritten, default, null);

        Assert.True(ok, "TryFormat reported failure although the destination was large enough");
        Assert.Equal("hello", new string(destination, 0, charsWritten));
    }

    [Fact]
    public void TryFormat_Utf16_ReturnsFalseWhenDestinationTooSmall()
    {
        ImString text = "hello"u8;
        var destination = new char[2];

        var ok = text.TryFormat(destination.AsSpan(), out int _, default, null);

        Assert.False(ok, "TryFormat reported success although only 2 of 5 characters fit");
    }

    [Fact]
    public void ImInputString_CanBeWrittenIntoAnInterpolatedString()
    {
        var input = new ImInputString(32, "abc"u8);
        var destination = new char[64];

        // TryWrite stops at the first TryFormat failure, so this cannot run away the way
        // $"value={input}" does (that grows its buffer for as long as TryFormat says false).
        var ok = destination.AsSpan().TryWrite($"value={input}", out var charsWritten);

        Assert.True(ok, "writing an ImInputString into a 64-char buffer failed");
        Assert.Equal("value=abc", new string(destination, 0, charsWritten));
    }
}
