using Brutal.Enums;

namespace Brutal.Core.Tests;

public class EnumCompoundValuesTests
{
    [Flags]
    private enum Access
    {
        None = 0,
        Read = 1,
        Write = 2,
        ReadWrite = Read | Write,
    }

    [Flags]
    private enum OnlyBits : byte
    {
        None = 0,
        A = 1,
        B = 2,
    }

    [Fact]
    public void CompoundValues_does_not_list_the_zero_member()
    {
        Assert.DoesNotContain(Access.None, Enum<Access>.CompoundValues);
    }

    [Fact]
    public void CompoundValues_lists_only_the_multi_bit_members()
    {
        Assert.Equal(new[] { Access.ReadWrite }, Enum<Access>.CompoundValues);
    }

    [Fact]
    public void CompoundValues_is_empty_when_the_enum_has_no_multi_bit_members()
    {
        Assert.Empty(Enum<OnlyBits>.CompoundValues);
    }

    // Guard for the fix: this already holds on main.
    [Fact]
    public void BitValues_lists_only_the_single_bit_members()
    {
        Assert.Equal(new[] { Access.Read, Access.Write }, Enum<Access>.BitValues);
        Assert.Equal(new[] { OnlyBits.A, OnlyBits.B }, Enum<OnlyBits>.BitValues);
    }
}
