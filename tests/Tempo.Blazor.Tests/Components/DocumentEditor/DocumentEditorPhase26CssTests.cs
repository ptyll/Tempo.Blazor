using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 26 (decision DE-ALIGNMENT-RADIOGROUP): the checked segment of the table / cell alignment radio groups is drawn by the rule that matches the state
/// attribute the markup carries (<c>aria-checked</c>), in the light and dark theme (core tokens, no dark block) AND in forced colors, where the background and the
/// text color are replaced by the user agent and only a system-color fill keeps the choice visible.
/// </summary>
public sealed class DocumentEditorPhase26CssTests
{
    private static string Css(string file)
        => System.Text.RegularExpressions.Regex.Replace(
            File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", file)), @"/\*.*?\*/", string.Empty, System.Text.RegularExpressions.RegexOptions.Singleline);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static IEnumerable<(string Selectors, string Body)> Rules(string css)
    {
        // flat enough for these two files: every rule of the sheet, including the ones inside an @media block
        foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(css, @"(?<sel>[^{}@;]+)\{(?<body>[^{}]*)\}"))
        {
            yield return (System.Text.RegularExpressions.Regex.Replace(match.Groups["sel"].Value.Trim(), @"\s+", " "), match.Groups["body"].Value);
        }
    }

    [Theory]
    [InlineData(".tm-document-inspector-form__segmented-option[aria-checked=\"true\"]")]
    [InlineData(".tm-document-cell-properties__tile[aria-checked=\"true\"]")]
    public void TheCheckedSegment_IsPaintedWithThePrimaryTokens_ByTheRuleOfItsStateAttribute(string selector)
    {
        var rule = Rules(Css("_document-editor-panels.css")).First(candidate => candidate.Selectors.Contains(selector) && candidate.Body.Contains("--tm-color-primary"));

        rule.Body.Should().Contain("color: var(--tm-color-primary)").And.Contain("background: var(--tm-color-primary-subtle)");
        Css("_document-editor-panels.css").Should().NotContain("[data-theme=\"dark\"]", "the primary tokens flip with the theme; a component stylesheet carries no dark block");
    }

    [Fact]
    public void NoRulePaintsTheTableOrCellAlignmentSegments_WithAHigherSpecificityThanTheCheckedRule()
    {
        // The pre-phase-6 defect (plan b75365fb): `.tm-document-table-properties button` (0,1,1) beat the --active class (0,1,0), so the pressed segment looked like the rest.
        var panels = Css("_document-editor-panels.css") + Css("_document-editor.css") + Css("_document-editor-sheets.css");

        foreach (var rule in Rules(panels))
        {
            foreach (var selector in rule.Selectors.Split(','))
            {
                var trimmed = selector.Trim();
                (trimmed.StartsWith(".tm-document-table-properties button", StringComparison.Ordinal) || trimmed.StartsWith(".tm-document-cell-properties button", StringComparison.Ordinal))
                    .Should().BeFalse($"{trimmed}: a bare element rule over the segments would override the checked state");
            }
        }
    }

    /// <summary>The bodies of every <c>@media (forced-colors: active) { ... }</c> block of the sheet (brace matched), concatenated.</summary>
    private static string ForcedColorsBlocks(string css)
    {
        var blocks = new System.Text.StringBuilder();
        var start = 0;
        while ((start = css.IndexOf("@media (forced-colors: active)", start, StringComparison.Ordinal)) >= 0)
        {
            var open = css.IndexOf('{', start);
            var depth = 0;
            var end = open;
            for (; end < css.Length; end++)
            {
                if (css[end] == '{') depth++;
                else if (css[end] == '}' && --depth == 0) break;
            }

            blocks.AppendLine(css[(open + 1)..end]);
            start = end;
        }

        return blocks.ToString();
    }

    [Fact]
    public void InForcedColors_TheCheckedSegmentIsFilledWithHighlight_AndTheFocusIsAnOutlineThatReadsOnIt()
    {
        var forced = ForcedColorsBlocks(Css("_document-editor-panels.css"));
        forced.Should().NotBeEmpty();
        var rules = Rules(forced).ToList();

        // the fill: inside the forced-colors block, for the segment and for the tile
        foreach (var selector in new[] { ".tm-document-inspector-form__segmented-option[aria-checked=\"true\"]", ".tm-document-cell-properties__tile[aria-checked=\"true\"]" })
        {
            var fill = rules.First(rule => rule.Selectors.Contains(selector) && rule.Body.Contains("background: Highlight"));
            fill.Body.Should().Contain("forced-color-adjust: none").And.Contain("color: HighlightText");
        }

        // the focus ring: an inside outline, and on the checked (Highlight) fill it is HighlightText - CanvasText can vanish into Highlight
        rules.Should().Contain(rule => rule.Selectors.Contains(".tm-document-inspector-form__segmented-option:focus-visible") && rule.Body.Contains("outline: 2px solid CanvasText") && rule.Body.Contains("outline-offset: -3px"));
        rules.Should().Contain(rule => rule.Selectors.Contains(".tm-document-cell-properties__tile:focus-visible") && rule.Body.Contains("outline: 2px solid CanvasText"));
        rules.Should().Contain(rule => rule.Selectors.Contains(".tm-document-inspector-form__segmented-option[aria-checked=\"true\"]:focus-visible") && rule.Body.Contains("outline-color: HighlightText"));
        rules.Should().Contain(rule => rule.Selectors.Contains(".tm-document-cell-properties__tile[aria-checked=\"true\"]:focus-visible") && rule.Body.Contains("outline-color: HighlightText"));
        // the primary bar of the light theme is not painted over the Highlight fill
        rules.Should().Contain(rule => rule.Selectors.Contains(".tm-document-inspector-form__segmented-option[aria-checked=\"true\"]") && rule.Body.Contains("box-shadow: none"));

        // the tile rule sits AFTER the tile paint it overrides (equal specificity: the later one wins)
        var css = Css("_document-editor-panels.css");
        css.LastIndexOf("background: Highlight", StringComparison.Ordinal).Should().BeGreaterThan(css.IndexOf(".tm-document-cell-properties__tile[aria-checked=\"true\"],", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCheckedSegment_CarriesANonHueCue_AndTheFocusRingIsAnInsideOutline()
    {
        var css = Css("_document-editor-panels.css");
        var outsideForced = css.Replace(ForcedColorsBlocks(css), string.Empty);
        var rules = Rules(outsideForced).ToList();

        var checkedRule = rules.First(rule => rule.Selectors.Contains(".tm-document-inspector-form__segmented-option[aria-checked=\"true\"]") && rule.Body.Contains("--tm-color-primary"));
        checkedRule.Body.Should().Contain("box-shadow: inset 0 -2px 0 var(--tm-color-primary)", "a tint alone is told apart by hue only (WCAG 1.4.1)");

        var focus = rules.First(rule => rule.Selectors.Contains(".tm-document-inspector-form__segmented-option:focus-visible"));
        focus.Body.Should().Contain("outline: 2px solid var(--tm-color-text)").And.Contain("outline-offset: -3px");
        focus.Body.Should().NotContain("box-shadow", "an inset shadow paints only its first layer: the old ring was clipped by the tray");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCheckedSegment_BarAndFocusRing_ClearThreeToOne_AgainstTheirNeighbours(bool dark)
    {
        // the primary bar sits on the tray; the text-color focus ring on the tray (an unchecked segment) and on the checked tint
        ThemeCss.Ratio("var(--tm-color-primary)", "var(--tm-color-surface)", dark).Should().BeGreaterThanOrEqualTo(3, "the checked bar on the tray");
        ThemeCss.Ratio("var(--tm-color-text)", "var(--tm-color-surface)", dark).Should().BeGreaterThanOrEqualTo(3, "the focus ring on the tray");
        ThemeCss.Ratio("var(--tm-color-text)", "var(--tm-color-primary-subtle)", dark).Should().BeGreaterThanOrEqualTo(3, "the focus ring on the checked tint");
    }

    [Fact]
    public void TheHeaderFooterPresetThumbnails_DrawTheirMarksInTheSecondaryTextColor_InOneDeclaration()
    {
        var floating = Css("_document-editor-floating.css");
        var rules = Rules(floating).ToList();

        var thumb = rules.First(rule => rule.Selectors == ".tm-document-header-footer-menu__preview");
        thumb.Body.Should().Contain("var(--tm-color-surface)").And.Contain("border: 1px solid var(--tm-color-border)");
        rules.First(rule => rule.Selectors.Contains(".tm-document-header-footer-menu__preview::before")).Body.Should().Contain("background: var(--tm-color-text-secondary)", "the marks are the secondary text color, not a pale tint");
        foreach (var variant in new[] { "center", "right", "right-wide", "split" })
        {
            rules.Should().Contain(rule => rule.Selectors.StartsWith($".tm-document-header-footer-menu__preview--{variant}"), variant);
        }

        Css("_document-editor.css").Should().NotContain("header-footer-menu__preview", "the thumbnail is declared once, in the floating stylesheet (two competing declarations used to mix their paints)");
    }

    [Fact]
    public void TheSelectionMiniToolbar_StepsAside_WhileAHeaderFooterRegionMenuIsOpen()
    {
        var rule = Rules(Css("_document-editor-floating.css")).First(candidate => candidate.Selectors.Contains(".tm-document-editor__mini-toolbar") && candidate.Selectors.Contains("header-footer-fields"));

        rule.Selectors.Should().Contain("data-floating-kind=\"header-footer-presets\"");
        rule.Body.Should().Contain("visibility: hidden");
    }
}
