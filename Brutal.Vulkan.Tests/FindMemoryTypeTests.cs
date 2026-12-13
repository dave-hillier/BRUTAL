using Brutal.VulkanApi;

namespace Brutal.Vulkan.Tests;

public class FindMemoryTypeTests
{
    private const VkMemoryPropertyFlags DeviceLocal = VkMemoryPropertyFlags.DeviceLocalBit;
    private const VkMemoryPropertyFlags HostVisible = VkMemoryPropertyFlags.HostVisibleBit;
    private const VkMemoryPropertyFlags HostCoherent = VkMemoryPropertyFlags.HostCoherentBit;
    private const VkMemoryPropertyFlags HostCached = VkMemoryPropertyFlags.HostCachedBit;
    private const VkMemoryPropertyFlags Lazy = VkMemoryPropertyFlags.LazilyAllocatedBit;

    private static VkPhysicalDeviceMemoryProperties Types(params VkMemoryPropertyFlags[] flags)
    {
        var properties = new VkPhysicalDeviceMemoryProperties { MemoryTypeCount = flags.Length };
        for (var i = 0; i < flags.Length; i++)
            properties.MemoryTypes[i].PropertyFlags = flags[i];
        return properties;
    }

    // The memory types an Apple M2 reports through MoltenVK
    private static VkPhysicalDeviceMemoryProperties AppleSilicon() =>
        Types(DeviceLocal, DeviceLocal | HostVisible | HostCoherent | HostCached, DeviceLocal | Lazy);

    // A typical discrete GPU: nothing is both device-local and host-visible
    private static VkPhysicalDeviceMemoryProperties Discrete() =>
        Types(DeviceLocal, HostVisible | HostCoherent, HostVisible | HostCoherent | HostCached);

    private const int AllTypes = ~0;

    [Fact]
    public void A_preferred_flag_no_type_offers_does_not_stop_a_type_being_found()
    {
        var index = PhysicalDevice.FindMemoryType(
            AppleSilicon(),
            AllTypes,
            HostVisible,
            VkMemoryPropertyFlags.ProtectedBit
        );

        Assert.Equal(1, index);
    }

    [Fact]
    public void Preferring_host_memory_for_a_resource_that_can_only_be_device_local_still_finds_a_type()
    {
        // A depth image on Apple silicon may only use types 0 and 2, neither of which is host-visible.
        // This is what DeviceEx asks for with MemoryPreference.PreferCpu.
        const int typesZeroAndTwo = 0b101;

        var index = PhysicalDevice.FindMemoryType(
            AppleSilicon(),
            typesZeroAndTwo,
            VkMemoryPropertyFlags.None,
            HostVisible | HostCoherent
        );

        Assert.Equal(0, index);
    }

    [Fact]
    public void Preferring_device_local_host_visible_memory_on_a_discrete_gpu_still_finds_a_type()
    {
        // This is what DeviceEx asks for with MemoryPreference.PreferGpu on a mappable buffer.
        var index = PhysicalDevice.FindMemoryType(Discrete(), AllTypes, HostVisible, DeviceLocal);

        Assert.Equal(1, index);
    }

    [Fact]
    public void A_type_with_more_of_the_preferred_flags_wins_over_an_earlier_one_with_fewer()
    {
        // Lazily-allocated is not offered; type 2 has two of the three preferred flags, type 1 has one.
        var index = PhysicalDevice.FindMemoryType(Discrete(), AllTypes, HostVisible, HostCoherent | HostCached | Lazy);

        Assert.Equal(2, index);
    }

    [Fact]
    public void A_type_with_every_preferred_flag_is_returned()
    {
        Assert.Equal(2, PhysicalDevice.FindMemoryType(Discrete(), AllTypes, HostVisible, HostCached));
    }

    [Fact]
    public void No_type_with_the_required_flags_still_throws()
    {
        Assert.ThrowsAny<Exception>(() =>
            PhysicalDevice.FindMemoryType(Discrete(), AllTypes, DeviceLocal | HostVisible, VkMemoryPropertyFlags.None)
        );
    }
}
