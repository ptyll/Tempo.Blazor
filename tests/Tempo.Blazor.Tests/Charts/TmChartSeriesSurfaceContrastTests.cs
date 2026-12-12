using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Charts;

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8d
/// (<c>a57342bf-ed40-4b0c-b11d-db1fb815d24b</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. Light series 3/4/7/8 fail WCAG 1.4.11
/// (3:1) on <c>--tm-bg-surface</c> <c>#ffffff</c>. 8d lifts those four slots
/// to the 600-step (<c>#059669</c> / <c>#d97706</c> / <c>#0891b2</c> /
/// <c>#65a30d</c>) so they hold 3.77 / 3.19 / 3.68 / 3.09 on white AND
/// 5.57 / 6.59 / 5.70 / 6.80 on ink <c>#000000</c>
/// (<c>--tm-chart-funnel-label-inside-on-light</c>, <c>tokens.css:614</c>).
/// 700-step vs black falls to 3.83–4.21 and is rejected. Dark 400-tones
/// already hold (existing <c>DarkSeriesValues_HoldGraphicalContrast_OnTheDarkSurface</c>).
/// Measured ΔE (Machado 2009, review numbers): deuteranopia 1/5 ≈ 3.8;
/// protanopia 4/8 ≈ 11.6, 6/7 ≈ 9.4 — not a CVD-safe claim.
/// </summary>
public class TmChartSeriesSurfaceContrastTests
{
    private const string SkipReason =
        "Fáze 8d (a57342bf): --tm-chart-series-* 3:1 on --tm-bg-surface — docs/testmaster-upstream-2.19-inventory.md";

    [Fact(Skip = SkipReason)]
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
}
