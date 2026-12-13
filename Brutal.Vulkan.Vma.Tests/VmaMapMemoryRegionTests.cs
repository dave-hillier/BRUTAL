using System.Runtime.InteropServices;
using Brutal.Pointers;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using Brutal.VulkanApi.Vma;

namespace Brutal.Vulkan.Vma.Tests;

// IAllocator.MapMemory is asked for a region of an allocation, and the built-in DeviceEx allocator returns a
// pointer to the start of that region. vmaMapMemory always returns a pointer to the start of the whole
// allocation, so VmaAllocator has to step forward by the region's offset itself.
//
// The VMA native library is not loaded here: a block of ordinary memory stands in for the mapped allocation,
// and the tests call the part of VmaAllocator.MapMemory that turns vmaMapMemory's pointer into its result.
public unsafe class VmaMapMemoryRegionTests
{
    private const int AllocationSize = 256;

    private static AllocationMapInfo MapInfo(int offset, int size) =>
        new(new AllocationInfo(null!, new VkDeviceMemory(1), (ByteSize)AllocationSize, ByteSize.Zero, 0, 0))
        {
            Region = new MapRegion { Offset = (ByteSize)offset, Size = (ByteSize)size },
        };

    // Each byte of the stand-in allocation holds its own index
    private static byte* NewAllocation()
    {
        var allocation = (byte*)NativeMemory.Alloc(AllocationSize);
        for (var i = 0; i < AllocationSize; i++)
            allocation[i] = (byte)i;
        return allocation;
    }

    [Fact]
    public void Mapping_a_region_part_way_into_an_allocation_points_at_that_region()
    {
        var allocation = NewAllocation();
        try
        {
            byte* mapped = (byte*)VmaAllocator.MappedRegionPointer(allocation, MapInfo(offset: 64, size: 32));

            Assert.Equal((nint)(allocation + 64), (nint)mapped);
            Assert.Equal(64, *mapped);
        }
        finally
        {
            NativeMemory.Free(allocation);
        }
    }

    [Fact]
    public void Writing_through_a_mapped_region_leaves_the_start_of_the_allocation_alone()
    {
        var allocation = NewAllocation();
        try
        {
            // What BufferPartitionInfo.Map() does for a partition at offset 128 of a VMA buffer
            byte* mapped = (byte*)VmaAllocator.MappedRegionPointer(allocation, MapInfo(offset: 128, size: 16));
            new Span<byte>(mapped, 16).Fill(0xEE);

            Assert.Equal(0, allocation[0]);
            Assert.Equal(15, allocation[15]);
            Assert.Equal(0xEE, allocation[128]);
            Assert.Equal(0xEE, allocation[143]);
        }
        finally
        {
            NativeMemory.Free(allocation);
        }
    }

    [Fact]
    public void Mapping_from_offset_zero_points_at_the_start_of_the_allocation()
    {
        var allocation = NewAllocation();
        try
        {
            byte* mapped = (byte*)VmaAllocator.MappedRegionPointer(allocation, MapInfo(offset: 0, size: AllocationSize));

            Assert.Equal((nint)allocation, (nint)mapped);
        }
        finally
        {
            NativeMemory.Free(allocation);
        }
    }
}
