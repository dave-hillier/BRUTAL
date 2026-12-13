using System.Text;
using Brutal.Strings;

namespace Brutal.Strings.Tests;

public class AppendEmptyWhenFullTests
{
    [Fact]
    public void ValueStringBuilder_AppendEmptySpan_WhenExactlyFull_IsANoOp()
    {
        Span<byte> buffer = stackalloc byte[4]; // capacity 3 + null terminator
        var sb = buffer.ToStringBuilder();
        sb.Append("abc"u8);

        sb.Append(""u8);

        Assert.Equal("abc", Encoding.UTF8.GetString(sb.WrittenSpan));
        Assert.Equal(0, buffer[sb.Position]);
    }

    [Fact]
    public void ValueStringBuilder_AppendEmptyOrNullString_WhenExactlyFull_IsANoOp()
    {
        Span<char> buffer = stackalloc char[4];
        var sb = buffer.ToStringBuilder();
        sb.Append("abc");

        sb.Append("");
        sb.Append((string?)null);

        Assert.Equal("abc", sb.WrittenSpan.ToString());
    }

    [Fact]
    public void ValueStringBuilder_InterpolatedEmptyHole_WhenExactlyFull_IsANoOp()
    {
        Span<char> buffer = stackalloc char[4];
        var sb = buffer.ToStringBuilder();
        var suffix = "";

        sb.Append($"abc{suffix}");

        Assert.Equal("abc", sb.WrittenSpan.ToString());
    }

    [Fact]
    public void StringBuilder_AppendEmpty_AtMaxCapacity_IsANoOp()
    {
        var sb = new StringBuilder<byte>(capacity: 3, maxCapacity: 3);
        sb.Append("abc"u8);

        sb.Append(""u8);
        sb.Append("");
        sb.Append((string?)null);

        Assert.Equal("abc", Encoding.UTF8.GetString(sb.WrittenSpan));
    }

    [Fact]
    public void Append_NonEmpty_WhenExactlyFull_StillThrows()
    {
        var sb = new StringBuilder<byte>(capacity: 3, maxCapacity: 3);
        sb.Append("abc"u8);

        Assert.Throws<ArgumentOutOfRangeException>(() => sb.Append("d"u8));
        Assert.Throws<ArgumentOutOfRangeException>(() => sb.Append(7));
        Assert.Equal("abc", Encoding.UTF8.GetString(sb.WrittenSpan));
    }

    [Fact]
    public void Append_GrowsFromFull_WhenBelowMaxCapacity()
    {
        var sb = new StringBuilder<char>(capacity: 3);
        sb.Append("abc");

        sb.Append("");
        sb.Append(12345);
        sb.Append("é", 4);

        Assert.Equal("abc12345   é", sb.WrittenSpan.ToString());
    }
}
