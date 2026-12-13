using Brutal.Collections;

namespace Brutal.Collections.Tests;

public class NativeListSelfAppendTests
{
    // Each list is filled to exactly its capacity, so the append has to grow the buffer.
    private static NativeList<int> FullList(int count)
    {
        var list = new NativeList<int>();
        for (var i = 1; i <= count; i++)
            list.Add(i);
        list.TrimExcess();
        return list;
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(64)]
    public void AddRange_of_the_list_itself_appends_a_copy_of_its_items(int count)
    {
        using var list = FullList(count);
        var expected = Enumerable.Range(1, count).Concat(Enumerable.Range(1, count)).ToArray();

        list.AddRange(list);

        Assert.Equal(expected, list.AsSpan().ToArray());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(64)]
    public void AddRange_of_the_lists_own_span_appends_a_copy_of_its_items(int count)
    {
        using var list = FullList(count);
        var expected = Enumerable.Range(1, count).Concat(Enumerable.Range(1, count)).ToArray();

        list.AddRange(list.AsSpan());

        Assert.Equal(expected, list.AsSpan().ToArray());
    }

    [Fact]
    public void AddRange_of_a_slice_of_the_list_appends_a_copy_of_that_slice()
    {
        using var list = FullList(4);

        list.AddRange(list[..2]);

        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2 }, list.AsSpan().ToArray());
    }

    [Fact]
    public void AddRange_of_the_lists_own_native_span_appends_a_copy_of_its_items()
    {
        using var list = new NativeStrideList(ByteSize.Of<int>());
        for (var i = 1; i <= 4; i++)
            list.Add(i);
        list.TrimExcess();

        list.AddRange(list.AsNativeSpan());

        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2, 3, 4 }, list.AsSpan<int>().ToArray());
    }
}
