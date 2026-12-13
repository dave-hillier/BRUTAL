using System.Numerics;

namespace Brutal.Core.Tests;

public class BitOperationsExTests
{
    [Fact]
    public void TryGetBitIndex_finds_the_sign_bit_of_an_int()
    {
        // int.MinValue is 0x80000000: exactly one bit set, bit 31
        var found = BitOperations.TryGetBitIndex(int.MinValue, out var index);

        Assert.True(found, "int.MinValue has a single bit set");
        Assert.Equal(31, index);
    }

    [Fact]
    public void TryGetBitIndex_finds_the_sign_bit_of_an_sbyte()
    {
        var found = BitOperations.TryGetBitIndex(sbyte.MinValue, out var index);

        Assert.True(found, "sbyte.MinValue has a single bit set");
        Assert.Equal(7, index);
    }

    [Fact]
    public void TryGetBitIndex_finds_the_sign_bit_of_a_long()
    {
        var found = BitOperations.TryGetBitIndex(long.MinValue, out var index);

        Assert.True(found, "long.MinValue has a single bit set");
        Assert.Equal(63, index);
    }

    [Fact]
    public void TryGetBitIndex_gives_signed_and_unsigned_values_with_the_same_bits_the_same_answer()
    {
        Assert.True(BitOperations.TryGetBitIndex(0x80000000u, out var unsignedIndex));
        Assert.True(BitOperations.TryGetBitIndex(unchecked((int)0x80000000u), out var signedIndex));
        Assert.Equal(unsignedIndex, signedIndex);
    }

    // Guards for the fix: these already hold on main.

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(0x40000000, 30)]
    public void TryGetBitIndex_finds_a_single_low_bit(int mask, byte expected)
    {
        Assert.True(BitOperations.TryGetBitIndex(mask, out var index));
        Assert.Equal(expected, index);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(int.MinValue + 1)]
    public void TryGetBitIndex_rejects_zero_and_multi_bit_values(int mask)
    {
        Assert.False(BitOperations.TryGetBitIndex(mask, out var index));
        Assert.Equal(0, index);
    }
}
