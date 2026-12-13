using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Brutal.Vulkan.Abstractions.Tests;

// Vulkan allows the same descriptor type to appear more than once in VkDescriptorPoolCreateInfo::pPoolSizes
// and adds the counts together, so the pool's own bookkeeping has to add them together too.
public class DescriptorPoolBookkeepingTests
{
    private static VkDescriptorPoolSize Size(VkDescriptorType type, int count) =>
        new() { Type = type, DescriptorCount = count };

    private static int Remaining(DescriptorPoolEx.PoolSize[] poolSizes, VkDescriptorType type)
    {
        var remaining = 0;
        foreach (var poolSize in poolSizes)
            if (poolSize.Type == type)
                remaining += poolSize.RemainingCount;
        return remaining;
    }

    [Fact]
    public void A_type_listed_twice_can_be_allocated_up_to_the_combined_count()
    {
        var poolSizes = DescriptorPoolEx.BuildPoolSizes(
            [Size(VkDescriptorType.Sampler, 1), Size(VkDescriptorType.Sampler, 1)]
        );

        // Two sets of one sampler each
        var first = DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.Sampler, 1);
        var second = DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.Sampler, 1);

        Assert.Equal(DescriptorPoolEx.TakeResult.Ok, first);
        Assert.Equal(DescriptorPoolEx.TakeResult.Ok, second);
        Assert.Equal(0, Remaining(poolSizes, VkDescriptorType.Sampler));
    }

    [Fact]
    public void A_set_needing_more_than_either_entry_alone_still_fits()
    {
        var poolSizes = DescriptorPoolEx.BuildPoolSizes(
            [
                Size(VkDescriptorType.UniformBuffer, 2),
                Size(VkDescriptorType.Sampler, 4),
                Size(VkDescriptorType.UniformBuffer, 3),
            ]
        );

        Assert.Equal(
            DescriptorPoolEx.TakeResult.Ok,
            DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.UniformBuffer, 5)
        );
        Assert.Equal(0, Remaining(poolSizes, VkDescriptorType.UniformBuffer));
        Assert.Equal(4, Remaining(poolSizes, VkDescriptorType.Sampler));
    }

    [Fact]
    public void A_type_listed_twice_still_runs_out_at_the_combined_count()
    {
        var poolSizes = DescriptorPoolEx.BuildPoolSizes(
            [Size(VkDescriptorType.Sampler, 1), Size(VkDescriptorType.Sampler, 1)]
        );

        Assert.Equal(
            DescriptorPoolEx.TakeResult.OutOfDescriptors,
            DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.Sampler, 3)
        );
        Assert.Equal(2, Remaining(poolSizes, VkDescriptorType.Sampler));
    }

    [Fact]
    public void Freeing_gives_the_descriptors_back()
    {
        var poolSizes = DescriptorPoolEx.BuildPoolSizes(
            [Size(VkDescriptorType.Sampler, 1), Size(VkDescriptorType.Sampler, 1)]
        );

        DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.Sampler, 1);
        // Freeing a set is taking a negative count
        DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.Sampler, -1);

        Assert.Equal(2, Remaining(poolSizes, VkDescriptorType.Sampler));
    }

    [Fact]
    public void A_type_the_pool_was_not_created_with_is_reported()
    {
        var poolSizes = DescriptorPoolEx.BuildPoolSizes([Size(VkDescriptorType.Sampler, 1)]);

        Assert.Equal(
            DescriptorPoolEx.TakeResult.TypeNotFound,
            DescriptorPoolEx.TakeDescriptors(poolSizes, VkDescriptorType.UniformBuffer, 1)
        );
    }
}
