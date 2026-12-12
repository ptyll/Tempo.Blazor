using System.Globalization;
using Bunit;
using FluentAssertions;
using Tempo.Blazor.Demo.SharedUI.Layout;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>
/// Phase 8: the demo language switcher offers a test-only pseudo-RTL culture (<c>ar-XA</c>) and
/// treats it as distinct from the four shipped languages. It is not a package language.
/// </summary>
public sealed class LanguageSwitcherRtlTests : BunitContext
{
    public LanguageSwitcherRtlTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void TheSwitcherOffersThePseudoRtlCulture_BesideTheFourShippedLanguages()
    {
        var cut = Render<LanguageSwitcher>();

        cut.Find("[data-testid='language-switcher-en']").Should().NotBeNull();
        cut.Find("[data-testid='language-switcher-cs']").Should().NotBeNull();
        cut.Find("[data-testid='language-switcher-sk']").Should().NotBeNull();
        cut.Find("[data-testid='language-switcher-fr']").Should().NotBeNull();
        cut.Find("[data-testid='language-switcher-ar-xa']").Should().NotBeNull(
            "ar-XA is the demo/test-only RTL culture: .NET reports IsRightToLeft and it is not a shipped package language");
        cut.Find("[data-testid='language-switcher-ar-xa']").GetAttribute("lang").Should().Be("ar-XA");
    }

    [Fact]
    public void AnEnglishUi_DoesNotMarkTheRtlControlPressed()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            var cut = Render<LanguageSwitcher>();

            cut.Find("[data-testid='language-switcher-en']").GetAttribute("aria-pressed").Should().Be("true");
            cut.Find("[data-testid='language-switcher-ar-xa']").GetAttribute("aria-pressed").Should().Be("false");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void AnArXaUi_MarksOnlyTheRtlControlPressed_NotEnglish()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-XA");
            var cut = Render<LanguageSwitcher>();

            cut.Find("[data-testid='language-switcher-ar-xa']").GetAttribute("aria-pressed").Should().Be("true",
                "the switcher compares CultureInfo.Name, not TwoLetterISOLanguageName — ar-XA is not 'ar'");
            cut.Find("[data-testid='language-switcher-en']").GetAttribute("aria-pressed").Should().Be("false");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void ChoosingTheRtlCulture_PersistsArXa_NotATwoLetterCode()
    {
        JSInterop.SetupModule("./_content/Tempo.Blazor.Demo.SharedUI/js/demo-interop.js")
            .SetupVoid("setCultureCookie", _ => true);
        var cut = Render<LanguageSwitcher>();

        cut.Find("[data-testid='language-switcher-ar-xa']").Click();

        var stored = JSInterop.Invocations
            .Where(invocation => invocation.Identifier == "localStorage.setItem")
            .Select(invocation => invocation.Arguments)
            .FirstOrDefault(arguments => arguments.Count >= 2
                && string.Equals(arguments[0] as string, "tm-demo-culture", StringComparison.Ordinal));

        stored.Should().NotBeNull("the demo persists the culture the hosts re-read on the next boot");
        stored![1].Should().Be("ar-XA",
            "a two-letter 'ar' would collide with a real Arabic locale and is not the RTL fixture");
    }
}
