using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

// The phone-layout contracts of phases 19 and 20 (the mini toolbar, the zoom pill, the sheets), split out of TmDocumentEditorCssTests so neither file crosses the
// 1200-line ceiling (SourceFileLengthTests); the helpers (ReadComponentCss, CssRules) are shared.
public partial class TmDocumentEditorCssTests
{
    [Fact]
    public void MiniToolbar_ButtonsNeverShrink_AreFingerSizedOnThePhoneLayout_AndShowThereIsMoreToScroll()
    {
        var rules = CssRules.Parse(ReadComponentCss("_document-editor-sheets.css"));

        CssRules.Body(rules, ".tm-document-editor__mini-toolbar > button").Should().Contain("flex: none", "the row scrolls sideways instead of squeezing a button to 16 px");
        var phone = CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-editor__mini-toolbar > select");
        phone = phone + CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-editor__mini-toolbar > button");
        phone.Should().Contain("inline-size: var(--tm-touch-target)").And.Contain("block-size: var(--tm-touch-target)", "every button and select of the phone toolbar is a finger-sized target");
        CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-image-wrap-panel__btn").Should()
            .Contain("min-block-size: var(--tm-touch-target)").And.Contain("min-inline-size: var(--tm-touch-target)");

        // The scroll cue: a fade that follows the content (local) and a shadow that stays with the box (scroll), both edges, tokens only.
        var cue = CssRules.Body(rules, ".tm-document-editor__mini-toolbar");
        cue.Should().Contain("local").And.Contain("scroll").And.Contain("to right").And.Contain("to left").And.NotMatchRegex(@"#[0-9a-fA-F]{3,8}\b|rgba?\(");

        // Docked above the action bar on a phone, never over the selected text.
        var docked = CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-editor__mini-toolbar[data-docked=\"true\"]");
        docked.Should().Contain("inset-block-end: calc(var(--tm-document-action-bar-block)").And.Contain("transform: none");
    }

    [Fact]
    public void PhoneCanvas_ClaimsThePinchOnACoarsePointer_AndTheZoomPillSitsAboveTheActionBar()
    {
        var css = ReadComponentCss("_document-editor-sheets.css");
        var rules = CssRules.Parse(css);

        css.Should().Contain("@media (pointer: coarse)");
        CssRules.Body(rules, ".tm-document-editor .tm-document-canvas-engine-host").Should().Contain("touch-action: pan-x pan-y");
        CssRules.Body(rules, ".tm-document-editor__zoom-pill-slot").Should().Contain("position: sticky").And.Contain("inset-block-end: var(--tm-document-action-bar-block)");
        CssRules.Body(rules, ".tm-document-editor[data-frame=\"bounded\"] .tm-document-editor__zoom-pill-slot").Should().Contain("position: relative");
        CssRules.Body(rules, ".tm-document-zoom-pill__button").Should().Contain("min-block-size: var(--tm-touch-target)").And.Contain("var(--tm-radius-pill)");
        CssRules.Body(rules, ".tm-document-zoom-pill__item").Should().Contain("min-block-size: var(--tm-touch-target)");
    }

    [Fact]
    public void ActionBarPrimaryTile_ClearsTheTextContrast_InBothThemes()
    {
        var sheets = CssRules.Parse(ReadComponentCss("_document-editor-sheets.css"));
        var tile = CssRules.Body(sheets, ".tm-document-editor .tm-document-editor__action-bar .tm-mobile-action-bar__action--primary");
        tile.Should().Contain("color: var(--tm-color-on-primary-fixed)").And.Contain("background: var(--tm-color-primary-solid)");

        // Both themes resolve the solid primary to the 600 step and the fixed on-colour to white: measure that pair.
        var root = FindRepositoryRoot();
        foreach (var file in new[] { "tokens.css", "tokens-dark.css" })
        {
            var tokens = File.ReadAllText(Path.Combine(root, "src", "Tempo.Blazor", "wwwroot", "css", file));
            tokens.Should().Contain("--tm-color-primary-solid:", file);
            System.Text.RegularExpressions.Regex.IsMatch(tokens, @"--tm-color-primary-solid:\s*var\(--tm-color-primary-600\)").Should().BeTrue($"{file} maps the solid primary to the 600 step");
        }

        var light = File.ReadAllText(Path.Combine(root, "src", "Tempo.Blazor", "wwwroot", "css", "tokens.css"));
        var primary600 = System.Text.RegularExpressions.Regex.Match(light, @"--tm-color-primary-600:\s*(#[0-9a-fA-F]{6})").Groups[1].Value;
        var white = System.Text.RegularExpressions.Regex.Match(light, @"--tm-color-white:\s*(#[0-9a-fA-F]{6})").Groups[1].Value;
        primary600.Should().NotBeEmpty();
        white.Should().NotBeEmpty();
        ContrastRatio(white, primary600).Should().BeGreaterThanOrEqualTo(4.5, "white text on the solid primary, the pair both themes use for the Save tile");
    }

    private static double ContrastRatio(string foreground, string background)
    {
        static double Luminance(string hex)
        {
            double Channel(int offset)
            {
                var value = Convert.ToInt32(hex.Substring(offset, 2), 16) / 255d;
                return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }

            hex = hex.TrimStart('#');
            return 0.2126 * Channel(0) + 0.7152 * Channel(2) + 0.0722 * Channel(4);
        }

        var a = Luminance(foreground);
        var b = Luminance(background);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    [Fact]
    public void PhoneObjectSheets_HaveAnEvenWrapGrid_FullWidthSegments_AndTheRulerIsHidden()
    {
        var rules = CssRules.Parse(ReadComponentCss("_document-editor-sheets.css"));

        var tiles = CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-image-inspector__tiles");
        tiles.Should().Contain("repeat(4, minmax(0, 1fr))").And.Contain("grid-auto-rows: 1fr");
        CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-inspector-form__segmented").Should().Contain("inline-size: 100%");
        CssRules.Body(rules, ".tm-document-table-rows-columns__button").Should().Contain("min-block-size: var(--tm-touch-target)");

        // L1: the ruler a host switched on is never drawn on a phone - the rule is what guarantees it.
        var chrome = CssRules.Parse(ReadComponentCss("_document-editor-canvas-chrome.css"));
        CssRules.Body(chrome, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-canvas-ruler-shell").Should().Contain("display: none");
    }

    [Fact]
    public void PhoneLayout_TunesTheActionBarTilesAndTheKebabSheet_ForNarrowColumns()
    {
        var sheets = ReadComponentCss("_document-editor-sheets.css");
        var rules = CssRules.Parse(sheets);

        sheets.Should().Contain("@container tm-doc-editor (width < 22.5rem)", "the 320 px tiles take the bar's gutters back");
        CssRules.Body(rules, ".tm-document-editor__header-kebab-body .tm-btn").Should().Contain("min-block-size: var(--tm-touch-target)").And.Contain("inline-size: 100%");
        CssRules.Body(rules, ".tm-document-editor[data-layout=\"tablet\"] .tm-document-side-panel[data-tab-style=\"text\"] .tm-document-side-panel__tab")
            .Should().Contain("min-height: var(--tm-touch-target)");
        CssRules.Body(CssRules.Parse(ReadComponentCss("_document-editor-panels.css")), ".tm-document-diff__segments").Should().Contain("flex: 1 1 100%");
    }

    [Fact]
    public void MiniToolbarScrollCue_IsWrittenInTheWritingDirection_AndSwapsInRtl()
    {
        var css = ReadComponentCss("_document-editor-sheets.css");
        var rules = CssRules.Parse(css);

        var cue = CssRules.Body(rules, ".tm-document-editor__mini-toolbar");
        cue.Should().Contain("var(--tm-document-cue-toward-end)").And.Contain("var(--tm-document-cue-toward-start)")
            .And.Contain("var(--tm-document-cue-at-start)").And.Contain("var(--tm-document-cue-at-end)");
        cue.Should().NotContain("linear-gradient(to right").And.NotContain("linear-gradient(to left", "no gradient names a physical side any more");
        cue.Should().NotContain(" left center").And.NotContain(" right center");

        var rtl = CssRules.Body(rules, ".tm-document-editor__mini-toolbar:dir(rtl)");
        rtl.Should().Contain("--tm-document-cue-at-start: right").And.Contain("--tm-document-cue-at-end: left")
            .And.Contain("--tm-document-cue-toward-end: to left").And.Contain("--tm-document-cue-toward-start: to right");
    }

    [Fact]
    public void ImageCard_KeepsTheWrapGroupOnOneRow_AndIsWiderThanTheOldCardByOneSpace8()
    {
        var rules = CssRules.Parse(ReadComponentCss("_document-editor.css"));

        CssRules.Body(rules, ".tm-document-image-wrap-panel__group--segmented").Should().Contain("flex-wrap: nowrap");
        CssRules.Body(rules, ".tm-document-image-wrap-panel").Should().ContainAny("min(24rem + var(--tm-space-8)", "calc(24rem + var(--tm-space-8))");
        CssRules.Body(rules, ".tm-document-image-wrap-panel[data-actions-only=\"true\"]").Should().Contain("gap: 0");
    }

    [Fact]
    public void ZoomPill_MarksTheCheckedRadio_WithTheCheckIconAndAForcedColorsOutline()
    {
        var css = ReadComponentCss("_document-editor-sheets.css");
        var rules = CssRules.Parse(css);

        CssRules.Body(rules, ".tm-document-zoom-pill__item[aria-checked=\"true\"]").Should().Contain("color: var(--tm-color-primary)").And.Contain("background: var(--tm-color-primary-subtle)");
        css.Should().NotContain("[aria-pressed=\"true\"]", "the entries are radios now");
        CssRules.Body(rules, ".tm-document-zoom-pill__check").Should().Contain("margin-inline-start: auto");
        css.Should().Contain("@media (forced-colors: active)");
        var forced = css[css.IndexOf("@media (forced-colors: active)", StringComparison.Ordinal)..];
        forced.Should().Contain(".tm-document-zoom-pill__item[aria-checked=\"true\"]").And.Contain("outline:").And.Contain("Highlight");
    }
}
