using System.Diagnostics.CodeAnalysis;
using Brutal.Localization;

namespace Brutal.Localization.Tests;

public class LocalizedStringsBadTranslationTests
{
    // Returns a translation whose placeholder does not exist in the template, which LString.Localize rejects.
    private static bool UnknownPlaceholderProvider(LString lString, [NotNullWhen(true)] out string? localized)
    {
        localized = "Bonjour {Nom}";
        return true;
    }

    [Fact]
    public void Create_that_throws_does_not_register_the_LString()
    {
        var strings = new LocalizedStrings();
        strings.SetLocalizedStringProvider(UnknownPlaceholderProvider);

        Assert.Throws<ArgumentException>(() => strings.Create("greeting", "Hello {Name}"));

        Assert.False(strings.TryGet(LStringId.From("greeting"), out _), "the failed Create left an LString registered");
        Assert.Empty(strings.LStringInstances);
    }

    [Fact]
    public void Create_can_be_retried_after_a_failed_Create()
    {
        var strings = new LocalizedStrings();
        strings.SetLocalizedStringProvider(UnknownPlaceholderProvider);
        Assert.Throws<ArgumentException>(() => strings.Create("greeting", "Hello {Name}"));

        strings.RemoveLocalizedStringProvider();
        var greeting = strings.Create("greeting", "Hello {Name}");

        Assert.Equal("Hello Bob", greeting.Format("Bob"));
    }

    [Fact]
    public void Create_with_a_duplicate_id_still_throws_and_keeps_the_original()
    {
        var strings = new LocalizedStrings();
        var original = strings.Create("greeting", "Hello {Name}");

        Assert.Throws<ArgumentException>(() => strings.Create("greeting", "Other {Name}"));

        Assert.True(strings.TryGet(LStringId.From("greeting"), out var found));
        Assert.Same(original, found);
    }

    [Fact]
    public void SetLocalizedStringProvider_localizes_the_other_strings_when_one_translation_is_rejected()
    {
        var strings = new LocalizedStrings();
        var first = strings.Create("first", "Hi {Name}");
        var second = strings.Create("second", "Bye {Name}");

        bool Provider(LString lString, [NotNullWhen(true)] out string? localized)
        {
            localized = lString.Id.ToString() == "first" ? "Salut" /* placeholder missing */ : "Ciao {Name}";
            return true;
        }

        // The rejected translation is still reported.
        Assert.Throws<ArgumentException>(() => strings.SetLocalizedStringProvider(Provider));

        Assert.NotNull(strings.LocalizedStringProvider);
        Assert.Equal("Ciao Bob", second.Format("Bob"));
        // The rejected string falls back to its template.
        Assert.Equal("Hi Bob", first.Format("Bob"));
    }
}
