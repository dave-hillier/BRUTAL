using Brutal.Pointers;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Brutal.Vulkan.Abstractions.Tests;

// VkMappedMemoryRange.offset counts from the start of the VkDeviceMemory object. An allocator that
// sub-allocates (VMA does) puts an allocation at AllocOffset inside a shared VkDeviceMemory block, and a
// map region is relative to the allocation, so the range to flush starts at AllocOffset + Region.Offset.
public class MappedMemoryRangeTests
{
    // Stands in for a sub-allocating allocator; mapping hands back a fixed address and touches no device
    private sealed class FakeAllocator : IAllocator
    {
        public Device GetDevice() => throw new NotSupportedException("no device in this test");

        public VkAllocator? VkAllocator => null;

        public unsafe Ptr MapMemory(in AllocationMapInfo allocationMapInfo) => (void*)0x10000;

        public void UnmapMemory(in AllocationMapInfo allocationMapInfo) { }
    }

    private static AllocationInfo Allocation(ulong allocOffset) =>
        new(
            new FakeAllocator(),
            new VkDeviceMemory(1),
            AllocSize: (ByteSize)256,
            AllocOffset: (ByteSize)(nuint)allocOffset,
            MemoryTypeIndex: 0,
            AllocHandle: 0
        );

    private static MapRegion Region(ulong offset, ulong size) =>
        new() { Offset = (ByteSize)(nuint)offset, Size = (ByteSize)(nuint)size };

    [Fact]
    public void Range_of_a_sub_allocation_starts_at_the_allocations_offset_in_the_memory_block()
    {
        var mapped = MappedMemory.Map(new AllocationMapInfo(Allocation(allocOffset: 4096)) { Region = Region(0, 256) });

        var range = mapped.MappedRange;

        Assert.Equal(4096UL, range.Offset.Value);
        Assert.Equal(256UL, range.Size.Value);
    }

    [Fact]
    public void Range_of_part_of_a_sub_allocation_adds_the_region_offset()
    {
        var mapped = MappedMemory.Map(new AllocationMapInfo(Allocation(allocOffset: 4096)) { Region = Region(64, 32) });

        var range = mapped.MappedRange;

        Assert.Equal(4096UL + 64UL, range.Offset.Value);
        Assert.Equal(32UL, range.Size.Value);
    }

    [Fact]
    public void Range_of_an_offset_view_of_a_sub_allocation_adds_both_offsets()
    {
        var mapped = MappedMemory
            .Map(new AllocationMapInfo(Allocation(allocOffset: 4096)) { Region = Region(64, 128) })
            .Offset(Region(16, 8));

        var range = mapped.MappedRange;

        Assert.Equal(4096UL + 64UL + 16UL, range.Offset.Value);
        Assert.Equal(8UL, range.Size.Value);
    }

    [Fact]
    public void Range_of_a_dedicated_allocation_is_the_region()
    {
        var mapped = MappedMemory.Map(new AllocationMapInfo(Allocation(allocOffset: 0)) { Region = Region(64, 32) });

        var range = mapped.MappedRange;

        Assert.Equal(new VkDeviceMemory(1), range.Memory);
        Assert.Equal(64UL, range.Offset.Value);
        Assert.Equal(32UL, range.Size.Value);
    }
}
