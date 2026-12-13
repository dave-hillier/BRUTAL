using Brutal.Localization.ResX;

namespace Brutal.Localization.Tests;

public class ResXConvertToCSharpTests
{
    [Fact]
    public void ToCSharp_closes_the_class()
    {
        var code = ResXConvert.ToCSharp(new ResXFile([new ResXData("Greeting", "Hello", null)]));

        Assert.Equal(1, code.Count(c => c == '{'));
        Assert.Equal(1, code.Count(c => c == '}'));
        Assert.EndsWith("}", code.TrimEnd());
    }

    [Fact]
    public void ToCSharp_with_no_data_is_an_empty_class()
    {
        var code = ResXConvert.ToCSharp(new ResXFile());

        Assert.Equal(["internal class Class1", "{", "}"], code.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    [Fact]
    public void ToCSharp_escapes_quotes_backslashes_and_newlines_in_the_value()
    {
        var code = ResXConvert.ToCSharp(new ResXFile([new ResXData("Quote", "say \"hi\"\r\nC:\\dir\t.", null)]));

        // The field initializer must be one valid C# string literal on one line.
        Assert.Contains("public string Quote = \"say \\\"hi\\\"\\r\\nC:\\\\dir\\t.\";", code);
    }

    [Fact]
    public void ToCSharp_leaves_plain_values_as_they_are()
    {
        var code = ResXConvert.ToCSharp(new ResXFile([new ResXData("Greeting", "Héllo, wörld", "a comment")]));

        Assert.Contains("public string Greeting = \"Héllo, wörld\";", code);
        Assert.Contains("/// a comment", code);
    }
}
