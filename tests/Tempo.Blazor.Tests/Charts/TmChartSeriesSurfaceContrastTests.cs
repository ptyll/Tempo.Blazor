using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Charts;

/// <summary>
/// Fáze 8d (plan 48c82ec9, <c>a57342bf-ed40-4b0c-b11d-db1fb815d24b</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. Light series 3/4/7/8 lift to the 600-step
/// (<c>#059669</c> / <c>#d97706</c> / <c>#0891b2</c> / <c>#65a30d</c>) so they hold
/// 3.77 / 3.19 / 3.68 / 3.09 on white AND 5.57 / 6.59 / 5.70 / 6.80 on ink
/// <c>#000000</c> (<c>--tm-chart-funnel-label-inside-on-light</c>). 700-step vs
/// black falls to 3.83–4.21 and is rejected. Dark 400-tones already hold
/// (existing <c>DarkSeriesValues_HoldGraphicalContrast_OnTheDarkSurface</c>).
/// Measured ΔE (Machado 2009, review numbers): deuteranopia 1/5 ≈ 3.8;
/// protanopia 4/8 ≈ 9.7, 6/7 ≈ 9.4 — not a CVD-safe claim.
/// </summary>
public class TmChartSeriesSurfaceContrastTests
{
    [Fact]
    public void LightSeriesValues_HoldGraphicalContrast_OnTheLightSurface()
    {
        var tokens = ThemeCss.TokenGraph(dark: false);
        var surface = ThemeCss.ResolveColour("var(--tm-bg-surface)", tokens);

        for (var i = 1; i <= 8; i++)
        {
            var fill = ThemeCss.ResolveColour($"var(--tm-chart-series-{i})", tokens);
            ThemeCss.Contrast(fill, surface).Should().BeGreaterThanOrEqualTo(3,
                "light series {0} ({1}) must hold 3:1 on the light surface ({2}) — measured {3:0.00}:1 (CHART-SERIES-CONTRAST)",
                i, fill, surface, ThemeCss.Contrast(fill, surface));
        }
    }

    [Fact]
    public void LightSeriesInk_HoldsAa_OnEachSeriesFill()
    {
        var tokens = ThemeCss.TokenGraph(dark: false);
        var ink = ThemeCss.ResolveColour("var(--tm-chart-funnel-label-inside-on-light)", tokens);
        ink.Should().Be("#000000",
            "funnel inside-on-light ink is black; 600-step fills were chosen so they keep 4.5:1 on it");

        for (var i = 1; i <= 8; i++)
        {
            var fill = ThemeCss.ResolveColour($"var(--tm-chart-series-{i})", tokens);
            var paired = ThemeCss.ResolveColour($"var(--tm-chart-series-{i}-ink)", tokens);
            paired.Should().Be(ink, "light series {0} still uses the shared black ink", i);
            ThemeCss.Contrast(ink, fill).Should().BeGreaterThanOrEqualTo(4.5,
                "light series {0} ({1}) must hold 4.5:1 against ink {2} — measured {3:0.00}:1",
                i, fill, ink, ThemeCss.Contrast(ink, fill));
        }
    }

    [Fact]
    public void DocumentEditorCommentParticipants_AliasTheEightChartSeriesTokens()
    {
        var css = File.ReadAllText(Path.Combine(
            ThemeCss.RepositoryRoot().FullName,
            "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components",
            "_document-editor-comments.css"));

        for (var i = 0; i <= 7; i++)
        {
            css.Should().Contain(
                $"--tm-comment-participant-{i}: var(--tm-chart-series-{i + 1});",
                "comment-rail participant {0} must alias --tm-chart-series-{1} (CHART-SERIES-CONTRAST follows automatically)",
                i, i + 1);
        }
    }

    [Fact]
    public void DarkSeriesValues_AreUnchanged_FourHundredTones()
    {
        var tokens = ThemeCss.TokenGraph(dark: true);
        var expected = new[]
        {
            "#60a5fa", "#f87171", "#34d399", "#fbbf24",
            "#a78bfa", "#f472b6", "#22d3ee", "#a3e635",
        };
        for (var i = 1; i <= 8; i++)
        {
            ThemeCss.ResolveColour($"var(--tm-chart-series-{i})", tokens).Should().Be(expected[i - 1],
                "dark series {0} must stay the 400-tone (CHART-SERIES-CONTRAST does not retune dark)", i);
        }
    }
}
