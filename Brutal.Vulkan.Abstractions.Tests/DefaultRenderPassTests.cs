using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Brutal.Vulkan.Abstractions.Tests;

public class DefaultRenderPassTests
{
    private const VkFormat Format = VkFormat.R8G8B8A8UNorm;

    [Fact]
    public void Single_sample_color_attachment_keeps_what_was_rendered()
    {
        var color = DeviceExtensions.DescribeDefaultColorAttachment(Format, VkSampleCountFlags._1Bit);

        // The pass hands the image over ready to be sampled, so its contents have to survive the pass
        Assert.Equal(VkImageLayout.ShaderReadOnlyOptimal, color.FinalLayout);
        Assert.Equal(VkAttachmentStoreOp.Store, color.StoreOp);
    }

    [Fact]
    public void Multisampled_color_attachment_is_resolved_so_need_not_be_stored()
    {
        var color = DeviceExtensions.DescribeDefaultColorAttachment(Format, VkSampleCountFlags._4Bit);

        Assert.Equal(VkImageLayout.ColorAttachmentOptimal, color.FinalLayout);
        Assert.Equal(VkAttachmentStoreOp.DontCare, color.StoreOp);
        Assert.Equal(VkSampleCountFlags._4Bit, color.Samples);
    }

    [Fact]
    public void Color_attachment_is_cleared_and_uses_the_requested_format()
    {
        var color = DeviceExtensions.DescribeDefaultColorAttachment(Format, VkSampleCountFlags._1Bit);

        Assert.Equal(Format, color.Format);
        Assert.Equal(VkSampleCountFlags._1Bit, color.Samples);
        Assert.Equal(VkAttachmentLoadOp.Clear, color.LoadOp);
        Assert.Equal(VkImageLayout.Undefined, color.InitialLayout);
    }
}
