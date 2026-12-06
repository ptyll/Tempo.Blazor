using System.Text.RegularExpressions;
using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// 2.17 Fáze 5 / decision <c>BF-2.17-UPSTREAM-API</c> §6: opt-in <c>TmChip.RemoveHitArea</c>
/// paints a centred <c>::after</c> square of <c>var(--tm-touch-target)</c> over the glyph-sized
/// remove button. Default CSS is unchanged; there is no automatic coarse-pointer variant and no
/// <c>--tm-chip-remove-hit-size</c> hook.
/// </summary>
public class ChipRemoveHitAreaCssTests
{
    private static string ChipCss() => ThemeCss.ComponentCss("_chip.css");

    [Fact]
    public void RemoveHit_overlay_is_a_centred_touch_target_square()
    {
        var css = ChipCss();

        var remove = Regex.Match(
            css,
            @"\.tm-chip--remove-hit\s+\.tm-chip__remove\s*\{(?<body>[^}]*)\}");
        remove.Success.Should().BeTrue(
            "the opt-in modifier must position the remove button so its ::after can overlay it");
        ThemeCss.Normalise(remove.Groups["body"].Value).Should().Contain("position: relative");

        var overlay = Regex.Match(
            css,
            @"\.tm-chip--remove-hit\s+\.tm-chip__remove::after\s*\{(?<body>[^}]*)\}");
        overlay.Success.Should().BeTrue("the hit overlay is a ::after on the remove button");
        var body = ThemeCss.Normalise(overlay.Groups["body"].Value);
        body.Should().Contain("content:");
        body.Should().Contain("position: absolute");
        body.Should().Contain("width: var(--tm-touch-target)");
        body.Should().Contain("height: var(--tm-touch-target)");
        body.Should().Contain("top: 50%");
        body.Should().Contain("left: 50%");
        body.Should().Contain("transform: translate(-50%, -50%)",
            "the square is centred on the glyph so Sm/Md chip height does not grow");
    }

    [Fact]
    public void RemoveHit_has_no_size_token_and_no_coarse_pointer_auto_variant()
    {
        var css = ChipCss();

        css.Should().NotContain("--tm-chip-remove-hit-size",
            "the approved API uses RemoveHitArea + --tm-touch-target, not a chip-local size hook");

        var coarse = Regex.Match(
            css,
            @"@media\s*\(\s*pointer:\s*coarse\s*\)\s*\{(?<body>(?:[^{}]|\{[^{}]*\})*)\}",
            RegexOptions.Singleline);
        while (coarse.Success)
        {
            coarse.Groups["body"].Value.Should().NotContain("tm-chip__remove",
                "RemoveHitArea is opt-in; a coarse pointer must not grow the glyph by itself");
            coarse = coarse.NextMatch();
        }
    }

    [Fact]
    public void RemoveHit_pressed_toggle_wins_its_own_hit_area()
    {
        var css = ChipCss();
        var rule = Regex.Match(
            css,
            @"\.tm-chip__shell\.tm-chip--remove-hit\s*>\s*\.tm-chip--pressed\s*\{(?<body>[^}]*)\}");
        rule.Success.Should().BeTrue(
            "the pressed toggle must stack above the sibling remove overlay");
        var body = ThemeCss.Normalise(rule.Groups["body"].Value);
        body.Should().Contain("position: relative");
        body.Should().Contain("z-index: 1");
    }

    [Fact]
    public void RemoveHit_clickable_does_not_extend_overlay_over_the_label()
    {
        var css = ChipCss();
        var overlay = Regex.Match(
            css,
            @"\.tm-chip--clickable\.tm-chip--remove-hit\s+\.tm-chip__remove::after\s*\{(?<body>[^}]*)\}");
        overlay.Success.Should().BeTrue(
            "clickable span chips must not let the overlay cover the label");
        var body = ThemeCss.Normalise(overlay.Groups["body"].Value);
        body.Should().Contain("inset-inline-start: 0");

        var reserve = Regex.Match(
            css,
            @"\.tm-chip--clickable\.tm-chip--remove-hit\s+\.tm-chip__remove\s*\{(?<body>[^}]*)\}");
        reserve.Success.Should().BeTrue();
        ThemeCss.Normalise(reserve.Groups["body"].Value).Should().Contain("margin-inline-end:");
    }

    [Fact]
    public void RemoveHit_group_widens_gap_so_overlays_cannot_reach_neighbours()
    {
        var css = ChipCss();
        var group = Regex.Match(
            css,
            @"\.tm-chip-group:has\(\.tm-chip--remove-hit\)\s*\{(?<body>[^}]*)\}");
        group.Success.Should().BeTrue();
        var body = ThemeCss.Normalise(group.Groups["body"].Value);
        body.Should().Contain("row-gap: max(0.375rem, calc(var(--tm-touch-target) - 1.5rem))");
        body.Should().Contain("column-gap: max(0.375rem, calc(var(--tm-touch-target) - 1.5rem))");
    }

    [Fact]
    public void RemoveHit_hides_overlay_on_disabled_chips()
    {
        var css = ChipCss();
        css.Should().Contain(".tm-chip-disabled.tm-chip--remove-hit .tm-chip__remove::after");
        css.Should().Contain(".tm-chip__shell.tm-chip--remove-hit:has(.tm-chip-disabled) .tm-chip__remove::after");
        css.Should().Contain("content: none");
    }

    [Fact]
    public void Bundled_stylesheet_carries_the_remove_hit_overlay()
    {
        var bundled = ThemeCss.BundledCss();
        bundled.Should().Contain(".tm-chip--remove-hit .tm-chip__remove::after",
            "a CSS-touching change must land in the committed tempo-blazor.bundled.css");
        bundled.Should().Contain("var(--tm-touch-target)");
        bundled.Should().Contain(".tm-chip__shell.tm-chip--remove-hit>.tm-chip--pressed");
        bundled.Should().Contain(".tm-chip-group:has(.tm-chip--remove-hit)");
        bundled.Should().Contain(".tm-avatar-image{color:transparent;}");
    }
}
