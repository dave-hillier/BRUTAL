using Brutal.Localization.ResX;

namespace Brutal.Localization.Tests;

public class ResXRoundTripTests
{
    private static ResXData RoundTrip(string value, string? comment = null)
    {
        var text = new StringWriter();
        using (var writer = new ResXWriter(text))
            writer.AddString("Key", value, comment);

        using var reader = new ResXReader(new StringReader(text.ToString()));
        return reader.Data["Key"];
    }

    [Theory]
    [InlineData("one\r\ntwo")]
    [InlineData("one\rtwo")]
    [InlineData("\r\n")]
    [InlineData("mixed\r\nline\nends\r")]
    public void Value_with_carriage_returns_survives_a_write_then_read(string value)
    {
        Assert.Equal(value, RoundTrip(value).Value);
    }

    [Fact]
    public void Comment_with_carriage_returns_survives_a_write_then_read()
    {
        Assert.Equal("first\r\nsecond", RoundTrip("v", "first\r\nsecond").Comment);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain")]
    [InlineData("one\ntwo")]
    [InlineData("  padded\t")]
    [InlineData("<&>\"'")]
    public void Other_values_survive_a_write_then_read(string value)
    {
        Assert.Equal(value, RoundTrip(value).Value);
    }

    [Fact]
    public void Build_keeps_the_data_element_layout()
    {
        var built = new ResXFile([new ResXData("Key", "plain", "note")]).Build().ReplaceLineEndings("\n");

        Assert.EndsWith(
            "<data name=\"Key\" xml:space=\"preserve\">\n  <value>plain</value>\n  <comment>note</comment>\n</data>\n</root>\n",
            built
        );
    }
}
