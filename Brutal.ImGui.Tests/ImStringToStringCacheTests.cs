using System.Text;
using Brutal.ImGuiApi;

namespace Brutal.ImGui.Tests;

public class ImStringToStringCacheTests
{
    [Fact]
    public void ToString_ReturnsTheStringsOwnText_ForManyDistinctStrings()
    {
        Assert.True(ImString.CacheToString); // the default

        // 2,000,000 distinct strings against a 32-bit key: around 450 colliding pairs are expected,
        // whatever the per-process hash seed is.
        const int count = 2_000_000;
        var mismatches = new List<string>();
        for (var i = 0; i < count && mismatches.Count < 3; i++)
        {
            var expected = "item-" + i;
            ImString text = Encoding.UTF8.GetBytes(expected);

            var actual = text.ToString();

            if (actual != expected)
                mismatches.Add($"ToString() of \"{expected}\" returned \"{actual}\"");
        }

        Assert.True(mismatches.Count == 0, string.Join("; ", mismatches));
    }
}
