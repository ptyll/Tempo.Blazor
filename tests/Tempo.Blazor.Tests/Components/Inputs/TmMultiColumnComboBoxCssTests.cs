using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;
using Tempo.Blazor.Tests.Theme;
using Xunit;

namespace Tempo.Blazor.Tests.Components.Inputs;

/// <summary>
/// Fáze 11 (plan bcf58df8): the in-modal dark axe pass flagged the dropdown grid headers
/// (<c>.tm-multi-column-combo-box__th</c>) for color-contrast — the scoped stylesheet painted
/// them with the UNDEFINED aliases <c>--tm-bg-subtle</c> / <c>--tm-bg-hover</c>, whose hardcoded
/// light fallbacks stayed light in dark mode while the defined (adapting) text tokens turned
/// light. The rules now read the canonical defined tokens.
/// </summary>
public class TmMultiColumnComboBoxCssTests
{
    private static string ScopedCss =>
        ThemeCss.StripComments(File.ReadAllText(Path.Combine(
            ThemeCss.RepositoryRoot().FullName,
            "src", "Tempo.Blazor", "Components", "Inputs", "TmMultiColumnComboBox.razor.css")));

    [Fact]
    public void GridHeader_And_RowHover_Read_Defined_Adaptive_Tokens()
    {
        var css = ScopedCss;

        css.Should().NotContain("--tm-bg-subtle", "the undefined alias is what broke dark contrast");
        css.Should().NotContain("--tm-bg-hover", "the undefined alias is what broke dark contrast");

        var thRule = RuleDeclarations(css, ".tm-multi-column-combo-box__th");
        thRule.Should().Contain("background: var(--tm-bg-surface-secondary)",
            "the header wash must follow the theme like every other surface");

        var hoverRule = RuleDeclarations(css, ".tm-multi-column-combo-box__tr:hover");
        hoverRule.Should().Contain("background: var(--tm-color-surface-hover)");
    }

    [Fact]
    public void The_Replacement_Tokens_Are_Declared_In_Both_Themes()
    {
        foreach (var token in new[] { "--tm-bg-surface-secondary", "--tm-color-surface-hover" })
        {
            var light = ThemeCss.TokenGraph(dark: false);
            var dark = ThemeCss.TokenGraph(dark: true);
            light.Should().ContainKey(token);
            dark.Should().ContainKey(token);

            var lightColour = ThemeCss.ResolveColour(light[token], light);
            var darkColour = ThemeCss.ResolveColour(dark[token], dark);
            lightColour.Should().NotBeNull();
            darkColour.Should().NotBeNull();
            lightColour.Should().NotBe(darkColour,
                $"{token} must adapt to the theme; a fixed colour is what failed the th in dark");
        }
    }

    private static string RuleDeclarations(string css, string selector)
    {
        var escaped = Regex.Escape(selector);
        var match = Regex.Match(css, $"{escaped}\\s*{{(?<body>.*?)}}", RegexOptions.Singleline);
        match.Success.Should().BeTrue($"the stylesheet must declare {selector}");
        return match.Groups["body"].Value.Trim();
    }
}
