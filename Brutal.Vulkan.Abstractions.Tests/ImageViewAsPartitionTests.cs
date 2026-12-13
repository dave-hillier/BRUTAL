using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Brutal.Vulkan.Abstractions.Tests;

public class ImageViewAsPartitionTests
{
    // An 8-layer 256x256 image with 4 mips; no device is needed to describe it.
    private static ImageEx Image() =>
        new(
            new ImageAllocationInfo
            {
                Image = new VkImage(1),
                Extent = new VkExtent3D { Width = 256, Height = 256, Depth = 1 },
                MipLevels = 4,
                ArrayLayers = 8,
            }
        );

    private static ImageViewEx View(ImageEx image, VkImageSubresourceRange range) =>
        new(null!, image, new VkImageView(1), VkImageViewType._2DArray, range, null);

    [Fact]
    public void AsPartition_covers_only_the_layers_of_the_view()
    {
        var view = View(
            Image(),
            new VkImageSubresourceRange { BaseMipLevel = 0, LevelCount = 1, BaseArrayLayer = 6, LayerCount = 2 }
        );

        var partition = view.AsPartition();
        var range = partition.LocalSubresourceRange;

        Assert.Equal(2, partition.ArrayCount);
        Assert.Equal(6, range.BaseArrayLayer);
        Assert.Equal(2, range.LayerCount);
    }

    [Fact]
    public void AsPartition_resolves_remaining_array_layers_against_the_image()
    {
        var view = View(
            Image(),
            new VkImageSubresourceRange
            {
                BaseMipLevel = 0,
                LevelCount = 1,
                BaseArrayLayer = 5,
                LayerCount = VK.REMAINING_ARRAY_LAYERS,
            }
        );

        Assert.Equal(3, view.AsPartition().ArrayCount);
    }

    [Fact]
    public void AsPartition_extent_is_the_size_of_the_views_base_mip()
    {
        var view = View(
            Image(),
            new VkImageSubresourceRange { BaseMipLevel = 2, LevelCount = 1, BaseArrayLayer = 0, LayerCount = 8 }
        );

        var extent = view.AsPartition().Extent;

        Assert.Equal(64, extent.Width);
        Assert.Equal(64, extent.Height);
        Assert.Equal(1, extent.Depth);
    }

    [Fact]
    public void TextureArrayPartitioner_over_a_view_only_hands_out_layers_the_image_has()
    {
        var image = Image();
        var view = View(
            image,
            new VkImageSubresourceRange { BaseMipLevel = 0, LevelCount = 1, BaseArrayLayer = 6, LayerCount = 2 }
        );
        var partitioner = new TextureArrayPartitioner(view.AsPartition());

        var layers = new List<int>();
        var request = new ImageViewPartitionInfo.CreateInfo(new VkExtent3D { Width = 256, Height = 256, Depth = 1 }, 1);
        while (layers.Count < 64 && partitioner.TryCreatePartition(request, out var slot))
            layers.Add(slot.LocalSubresourceRange.BaseArrayLayer);

        Assert.Equal([6, 7], layers);
        Assert.All(layers, layer => Assert.InRange(layer, 0, image.ArrayLayers - 1));
    }

    [Fact]
    public void AsPartition_of_a_view_of_the_whole_image_is_unchanged()
    {
        var image = Image();
        var view = View(image, image.GetFullRange(VkImageAspectFlags.ColorBit));

        var partition = view.AsPartition();

        Assert.Equal(8, partition.ArrayCount);
        Assert.Equal(0, partition.ArrayOffset);
        Assert.Equal(image.Extent, partition.Extent);
    }
}
