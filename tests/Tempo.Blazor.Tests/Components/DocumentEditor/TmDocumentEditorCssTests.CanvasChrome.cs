using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

// The phase-14 canvas chrome contracts (the 44 formerly dead ::deep(.x) rules of the canvas host), split out of TmDocumentEditorCssTests; the helpers are shared.
// The contract is semantic (selector exists in a valid form and carries its key declaration), never a pixel. Each assertion reads the declaration BODY of the
// selector it protects - a rule inserted after a selector that ends with a comma would otherwise silently absorb it.
public partial class TmDocumentEditorCssTests
{
    private const string ChromeCss = "_document-editor-canvas-chrome.css";

    private static readonly string[] EngineOwnedChromeClasses =
    [
        "tm-document-canvas-ruler-shell", "tm-document-canvas-ruler", "tm-document-canvas-ruler__controls", "tm-document-canvas-ruler__picker",
        "tm-document-canvas-ruler__track", "tm-document-canvas-ruler__marker", "tm-document-canvas-ruler__marker--first-line",
        "tm-document-canvas-ruler__tab-stop", "tm-document-canvas-ruler__tab-stop--center", "tm-document-canvas-ruler__tab-stop--right",
        "tm-document-canvas-ruler__tab-stop--decimal", "tm-document-canvas-ruler__tab-stop--bar", "tm-document-canvas-ruler__dialog",
        "tm-document-canvas-block-visualization-layer", "tm-document-canvas-block-boundary", "tm-document-canvas-nonprinting-mark",
        "tm-document-canvas-presence", "tm-document-canvas-presence__cursor", "tm-document-canvas-presence__label",
    ];

    private static string AllPackageCss()
    {
        var root = FindRepositoryRoot();
        var package = Path.Combine(root, "src", "Tempo.Blazor.DocumentEditor");
        var files = Directory.EnumerateFiles(Path.Combine(package, "wwwroot", "css", "components"), "*.css")
            .Concat(Directory.EnumerateFiles(Path.Combine(package, "Components"), "*.razor.css", SearchOption.AllDirectories));
        return string.Join("\n", files.Select(File.ReadAllText));
    }

    [Fact]
    public void CanvasChrome_IsImportedAfterTheOverlays_AndEveryEngineOwnedClassIsStyledOnlyThere()
    {
        var entry = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "tempo-blazor-document-editor.css"));
        entry.IndexOf("_document-editor-canvas-chrome.css", StringComparison.Ordinal).Should().BeGreaterThan(entry.IndexOf("_document-editor-canvas-overlays.css", StringComparison.Ordinal));

        // The chrome sheet is the ONLY place that styles an engine-owned class: a class styled in a second file is a collision (the phase-2 global rule vs a
        // revived one), and the Blazor scoped sheets cannot reach this DOM anyway.
        var package = Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor");
        var others = Directory.EnumerateFiles(Path.Combine(package, "wwwroot", "css", "components"), "*.css").Where(file => Path.GetFileName(file) != ChromeCss)
            .Concat(Directory.EnumerateFiles(Path.Combine(package, "Components"), "*.razor.css", SearchOption.AllDirectories));
        var otherRules = CssRules.Parse(string.Join("\n", others.Select(File.ReadAllText)));
        var chrome = CssRules.Parse(ReadComponentCss(ChromeCss));
        foreach (var cssClass in EngineOwnedChromeClasses)
        {
            otherRules.Where(rule => rule.Selectors.Contains("." + cssClass)).Should().BeEmpty($".{cssClass} is styled by a second rule outside {ChromeCss}");
            chrome.Count(rule => rule.Selectors.Contains("." + cssClass)).Should().BeGreaterThan(0, $".{cssClass} must have a rule in {ChromeCss}");
        }
    }

    [Fact]
    public void CanvasChrome_NoDeadScopedRuleIsLeftBehind_AndNothingDuplicatesTheInlineCanvasChrome()
    {
        var scoped = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "Components", "DocumentEditor", "TmDocumentCanvasEngineHost.razor.css"));

        // The engine DOM is styled by the global sheets; none of it comes back as a scoped rule (valid or not).
        foreach (var cssClass in EngineOwnedChromeClasses.Concat(new[]
                 {
                     "tm-document-canvas-engine", "tm-document-canvas-page-sentinel", "tm-document-canvas-caret", "tm-document-canvas-selection-rect",
                     "tm-document-canvas-table-cell-selection-rect", "tm-document-canvas-object-selection", "tm-document-canvas-object-resize-handle",
                     "tm-document-canvas-table-resize-preview",
                 }))
        {
            System.Text.RegularExpressions.Regex.IsMatch(scoped, $@"\.{System.Text.RegularExpressions.Regex.Escape(cssClass)}(?![\w-])")
                .Should().BeFalse($"TmDocumentCanvasEngineHost.razor.css must not style .{cssClass}");
        }

        // The caret, the selection rectangles, the object frame and the resize handles are painted INLINE by the engine (and on its canvas); a dead rule
        // for them was deleted, not revived, and the chrome sheet does not re-add a second paint outside forced colors.
        var chrome = CssRules.Parse(ReadComponentCss(ChromeCss));
        foreach (var cssClass in new[] { "tm-document-canvas-caret", "tm-document-canvas-selection-rect", "tm-document-canvas-object-selection" })
        {
            CssRules.Body(chrome, "." + cssClass).Should().NotContain("background", $".{cssClass} has no paint rule: the engine owns its colours");
        }
    }

    [Fact]
    public void CanvasChrome_Ruler_StaysVisibleOnAFittedPage_AndSticksToTheScrollerThroughASlotOutsideTheHost()
    {
        var css = ReadComponentCss(ChromeCss);
        var rules = CssRules.Parse(css);

        var slot = CssRules.Body(rules, ".tm-document-canvas-ruler-slot");
        slot.Should().Contain("position: sticky").And.Contain("inset-block-start: var(--tm-document-ribbon-block-size, 0px)")
            .And.Contain("z-index: 1", "the page scrolls UNDER the stuck ruler").And.Contain("display: flow-root");
        slot.Should().NotContain("overflow", "an overflow on the slot would make it the scroll container the ruler sticks to");
        // A flowing editor clips the ruler sideways (clip is no scroll container, the slot still sticks to the real scroller); the bounded frame does not.
        CssRules.Body(rules, ".tm-document-editor:not([data-frame=\"bounded\"]) .tm-document-canvas-ruler-slot").Should().Contain("overflow-x: clip");
        css.Should().NotContain("overflow-x: hidden", "hidden would make the slot (or the shell) a scroll container the ruler sticks to");
        CssRules.Body(rules, ".tm-document-canvas-ruler-shell").Should().NotContain("overflow");

        var shell = CssRules.Body(rules, ".tm-document-canvas-ruler-shell");
        shell.Should().Contain("display: grid").And.NotContain("center", "the engine aligns the card to the page by measurement, the shell does not centre it");
        shell.Should().Contain("justify-content: start").And.Contain("background: var(--tm-document-canvas-workspace-background)");
        CssRules.Body(rules, ".tm-document-canvas-ruler-shell[hidden]").Should().Contain("display: none", "the author display: grid must not defeat the hidden attribute (View > Ruler off)");

        // Nothing positions the ruler from the window, and nothing hides it for a fitted page.
        css.Should().NotContain("position: fixed").And.NotContain("100vw").And.NotContain("100vh").And.NotContain("100dvh");
        var all = AllPackageCss();
        System.Text.RegularExpressions.Regex.IsMatch(all, @"data-page-fit=""true""\]\s+\.tm-document-canvas-ruler-shell\s*\{").Should().BeFalse();

        // The ruler is no descendant of the host in any selector: the host is a scroll container.
        System.Text.RegularExpressions.Regex.IsMatch(css, @"\.tm-document-canvas-engine-host\s+\.tm-document-canvas-ruler").Should().BeFalse();

        // The slot mirrors the stage padding (same axis as the page) at the same container thresholds.
        css.Should().Contain("@container tm-doc-editor (width < 768px)");
        css.Should().Contain(".tm-document-editor[data-page-fit=\"true\"] .tm-document-canvas-ruler-slot");
    }

    [Fact]
    public void CanvasChrome_Ruler_CardTrackAndMarkersCarryTheirDeclarations()
    {
        var css = ReadComponentCss(ChromeCss);
        var rules = CssRules.Parse(css);

        CssRules.Body(rules, ".tm-document-canvas-ruler").Should().Contain("position: relative").And.Contain("background: var(--tm-color-surface)")
            .And.Contain("border-block: var(--tm-border-width) solid var(--tm-color-border)", "the card has no side borders: it is exactly as wide as the page track")
            .And.Contain("overflow: clip", "the rounded corners stay over the ticks");
        CssRules.Body(rules, ".tm-document-canvas-ruler__controls").Should().Contain("position: absolute")
            .And.Contain("inset-inline-start: var(--tm-space-1)", "the pickers ride on the card, they do not push the track off the page axis");
        CssRules.Body(rules, ".tm-document-canvas-ruler__picker").Should().Contain("var(--tm-color-text)").And.Contain("var(--tm-color-border)");

        // A real scale: ticks from the unit the engine writes, anchored at the left margin, growing from the bottom; the margins shaded; no centre line.
        var track = CssRules.Body(rules, ".tm-document-canvas-ruler__track");
        track.Should().Contain("position: relative").And.Contain("var(--tm-ruler-unit")
            .And.Contain("var(--tm-ruler-margin-start").And.Contain("var(--tm-ruler-margin-end")
            .And.Contain("background-position: 0 0, var(--tm-ruler-margin-start, 0px) 100%", "the ticks are anchored at the left margin and at the bottom edge")
            .And.Contain("repeat-x").And.Contain("--tm-document-ruler-shade: color-mix(in srgb, var(--tm-color-text) 8%, transparent)")
            .And.Contain("--tm-document-ruler-tick: var(--tm-border-color-strong)");
        track.Should().NotContain("to bottom", "the old centre line is gone");

        var markers = CssRules.Body(rules, ".tm-document-canvas-ruler__marker");
        markers.Should().Contain("position: absolute").And.Contain("block-size: 100%");
        // The margins are a 2 px full-height boundary handle in a strong border colour - not a warning-coloured square.
        var margin = CssRules.Body(rules, ".tm-document-canvas-ruler__marker--margin-left");
        margin.Should().Contain("var(--tm-border-color-strong)").And.Contain("calc(50% + 1px)").And.Contain("cursor: col-resize");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--margin-right").Should().Contain("var(--tm-border-color-strong)");
        css.Should().NotContain("--tm-color-warning", "the margins are not a warning");
        // The indents are Word-style triangles in the primary colour with a surface ring.
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--first-line").Should().Contain("border-block-start: var(--tm-space-2) solid var(--tm-color-primary)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--left-indent").Should().Contain("inset-block-end");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--right-indent").Should().Contain("border-block-end: var(--tm-space-2) solid var(--tm-color-primary)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--left-indent::after").Should().Contain("background: var(--tm-color-primary)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--first-line").Should().Contain("border-inline", "the triangle is built from borders");
        var ring = string.Concat(rules.Where(rule => rule.Selectors.Contains(".tm-document-canvas-ruler__marker--first-line") && rule.Selectors.Contains(".tm-document-canvas-ruler__marker--left-indent"))
            .Select(rule => rule.Body));
        ring.Should().Contain("drop-shadow(0 0 0.5px var(--tm-color-surface))", "a surface ring keeps the triangle readable on the ticks in both themes");

        CssRules.Body(rules, ".tm-document-canvas-ruler__tab-stop").Should().Contain("rotate: -45deg").And.Contain("translate: -50% -50%");
        CssRules.Body(rules, ".tm-document-canvas-ruler__tab-stop--center").Should().Contain("var(--tm-color-info)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__tab-stop--right").Should().Contain("var(--tm-color-success)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__tab-stop--decimal").Should().Contain("var(--tm-color-danger)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__tab-stop--bar").Should().Contain("var(--tm-color-text-muted)").And.Contain("rotate: 0deg");

        CssRules.Body(rules, ".tm-document-canvas-ruler__dialog").Should().Contain("position: absolute").And.Contain("inset-block-start: calc(100% + var(--tm-space-1))")
            .And.Contain("var(--tm-shadow-md)");
        foreach (var field in new[] { "input", "select", "button" })
        {
            CssRules.Body(rules, $".tm-document-canvas-ruler__dialog {field}").Should().Contain("var(--tm-color-border)").And.Contain("var(--tm-color-text)");
        }
    }

    [Fact]
    public void CanvasChrome_Ruler_KeepsAShortGapToThePage_HidesOnAPhoneAndKeepsTheRevealTargetsClear()
    {
        var css = ReadComponentCss(ChromeCss);
        var rules = CssRules.Parse(css);

        // The engine measures how far page one starts below its root (padding + gap) and the shell pulls the page up by that much less a short step; the stage
        // gives its own top padding up while the ruler is there (never in the reading mode, the print preview or on a phone, which have no ruler).
        CssRules.Body(rules, ".tm-document-canvas-ruler-shell").Should().Contain("margin-block-end: min(0px, calc(var(--tm-space-2) - var(--tm-document-canvas-page-inset-block)))");
        var stage = CssRules.Body(rules, ".tm-document-editor:not(.tm-document-editor--canvas-reading):not(.tm-document-editor--canvas-print-preview):not([data-layout=\"mobile\"]) .tm-document-canvas-ruler-slot:has(.tm-document-canvas-ruler-shell:not([hidden])) + .tm-document-canvas-engine-host .tm-document-canvas-engine-host__mount");
        stage.Should().Contain("padding-block-start: 0");

        // Phase G2: a phone has no ruler at all.
        CssRules.Body(rules, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-canvas-ruler-shell").Should().Contain("display: none");

        // A page / match / caret revealed "at the top" of the bounded scroller lands below the sticky ruler: the engine publishes its height on the editor root.
        CssRules.Body(rules, ".tm-document-editor[data-frame=\"bounded\"] [data-region=\"doc\"][data-scroll-viewport=\"true\"]")
            .Should().Contain("scroll-padding-block-start: var(--tm-document-ruler-block-size, 0px)");
    }

    [Fact]
    public void CanvasChrome_Ruler_IsReadableInForcedColors()
    {
        var css = ReadComponentCss(ChromeCss);
        var forced = css[css.IndexOf("@media (forced-colors: active)", StringComparison.Ordinal)..];
        var rules = CssRules.Parse(forced);

        CssRules.Body(rules, ".tm-document-canvas-ruler").Should().Contain("border-color: CanvasText").And.Contain("background: Canvas");
        // The ticks and the shading are gradients the UA does not recolour: they are redeclared through the custom properties the track paints with.
        CssRules.Body(rules, ".tm-document-canvas-ruler__track").Should().Contain("forced-color-adjust: none", "the UA drops background images (the tick gradients) otherwise").And.Contain("--tm-document-ruler-tick: CanvasText").And.Contain("--tm-document-ruler-shade: color-mix(in srgb, CanvasText 20%, transparent)");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--first-line").Should().Contain("border-block-start-color: CanvasText");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--left-indent").Should().Contain("border-block-end-color: CanvasText");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--left-indent::after").Should().Contain("background: CanvasText");
        CssRules.Body(rules, ".tm-document-canvas-ruler__marker--margin-left").Should().Contain("CanvasText").And.Contain("forced-color-adjust: none");
        CssRules.Body(rules, ".tm-document-canvas-ruler__picker").Should().Contain("border-color: CanvasText").And.Contain("forced-color-adjust: none");
        CssRules.Body(rules, ".tm-document-canvas-ruler__picker:focus-visible").Should().Contain("outline-color: Highlight");
        CssRules.Body(rules, ".tm-document-canvas-ruler-slot").Should().Contain("--tm-document-canvas-workspace-background: Canvas");
    }

    [Fact]
    public void CanvasChrome_BlockVisualizationAndNonPrintingMarks_AreTokenPaintedAndNeverCatchThePointer()
    {
        var rules = CssRules.Parse(ReadComponentCss(ChromeCss));

        CssRules.Body(rules, ".tm-document-canvas-block-visualization-layer").Should().Contain("position: absolute").And.Contain("inset: 0").And.Contain("pointer-events: none");
        CssRules.Body(rules, ".tm-document-canvas-block-boundary").Should().Contain("border: var(--tm-border-width) dashed").And.Contain("var(--tm-color-primary)")
            .And.Contain("position: absolute");
        CssRules.Body(rules, ".tm-document-canvas-nonprinting-mark").Should().Contain("var(--tm-color-primary)").And.Contain("position: absolute");
    }

    [Fact]
    public void CanvasChrome_Presence_CarriesTheShapeAndTheRuntimeColorOfTheUser()
    {
        var rules = CssRules.Parse(ReadComponentCss(ChromeCss));

        CssRules.Body(rules, ".tm-document-canvas-presence").Should().Contain("pointer-events: none", "a remote caret at the end of the text must never swallow the local click");
        var cursor = CssRules.Body(rules, ".tm-document-canvas-presence__cursor");
        cursor.Should().Contain("inline-size: 2px").And.Contain("background: var(--tm-document-canvas-presence-color, var(--tm-color-primary))");
        var label = CssRules.Body(rules, ".tm-document-canvas-presence__label");
        label.Should().Contain("max-inline-size: 14rem", "the E2E contract: the label is narrower than 224 px")
            .And.Contain("background: var(--tm-document-canvas-presence-color, var(--tm-color-primary))")
            .And.Contain("color: var(--tm-document-canvas-presence-ink, var(--tm-color-primary-contrast))", "the engine picks the ink by contrast from the colour of the user")
            .And.Contain("inset-block-end: 100%", "the label ends where the caret begins - it does not reach into the line above")
            .And.Contain("/ 1.2 var(--tm-font-sans)").And.Contain("text-overflow: ellipsis");
    }

    [Fact]
    public void CanvasChrome_ForcedColorsAndReducedMotion_AreExplicitAndPaintSystemColors()
    {
        var css = ReadComponentCss(ChromeCss);
        var forced = css[css.IndexOf("@media (forced-colors: active)", StringComparison.Ordinal)..];
        forced.Should().Contain("Highlight").And.Contain("Canvas").And.Contain("CanvasText");
        var rules = CssRules.Parse(forced);

        CssRules.Body(rules, ".tm-document-canvas-engine-host .tm-document-canvas-object-selection").Should().Contain("outline-color: Highlight !important");
        CssRules.Body(rules, ".tm-document-canvas-engine-host .tm-document-canvas-table-cell-selection-rect").Should().Contain("background: Highlight !important");
        CssRules.Body(rules, ".tm-document-canvas-engine-host .tm-document-canvas-presence__label").Should().Contain("background: Canvas").And.Contain("color: CanvasText");
        CssRules.Body(rules, ".tm-document-canvas-engine-host .tm-document-canvas-block-boundary").Should().Contain("border-color: CanvasText");

        // The blink is the stylesheet's (the engine no longer writes an inline animation): the keyframes and the animation are here, and a reader who asked for
        // reduced motion gets a steady caret from an ordinary rule - no !important, nothing inline to beat.
        css.Should().Contain("@keyframes tm-document-canvas-caret-blink").And.Contain("@media (prefers-reduced-motion: reduce)");
        var caret = CssRules.Body(CssRules.Parse(css), ".tm-document-canvas-caret");
        caret.Should().Contain("animation: tm-document-canvas-caret-blink 1.06s step-end infinite").And.Contain("animation: none;");
        css.Should().NotContain("animation: none !important");
    }

    [Fact]
    public void CanvasChrome_NeverReintroducesAScrollerOrAHeightOnTheHostOrTheEngineRoot_InTheBoundedFrame()
    {
        // Phase 12 contract (DE-BOUNDED-FRAME-DOC-SCROLLER): in the bounded frame the doc region is THE scroller and the canvas host grows with the pages.
        CssRules.Body(CssRules.Parse(ReadComponentCss("_document-editor.css")), ".tm-document-editor[data-frame=\"bounded\"] .tm-document-canvas-engine-host")
            .Should().Contain("overflow: visible");

        // The scoped host rule it overrides keeps a LOWER specificity than the bounded rule (one class + one attribute selector more).
        var all = CssRules.Parse(AllPackageCss());
        var boundedHost = all.Where(rule => rule.Selectors.Contains(".tm-document-editor[data-frame=\"bounded\"] .tm-document-canvas-engine-host")).ToList();
        boundedHost.Should().HaveCount(1, "no second rule may fight the bounded host rule");

        // Group C (engine root, page sentinel, print preview): none of the chrome rules sets an overflow / height / min-block-size on the host or the engine root.
        var forbidden = new System.Text.RegularExpressions.Regex(@"(^|;|\s)(overflow(-[xy])?|height|min-height|max-height|block-size|min-block-size|max-block-size)\s*:");
        foreach (var rule in CssRules.Parse(ReadComponentCss(ChromeCss)))
        {
            foreach (var selector in rule.Selectors)
            {
                var targetsHostOrRoot = System.Text.RegularExpressions.Regex.IsMatch(selector, @"(^|\s)\.tm-document-canvas-engine-host(\[[^\]]*\])?$|\.tm-document-canvas-engine(\[[^\]]*\])?$|\.tm-document-canvas-engine-host__(root|mount)$");
                if (targetsHostOrRoot)
                {
                    forbidden.IsMatch(rule.Body).Should().BeFalse($"{selector} must not carry an overflow / height / min-block-size in the bounded frame");
                }
            }
        }

        // The canvas host stylesheet and the chrome sheet have no rule for the engine root at all any more: the engine writes its display / gap / padding /
        // background inline (the reading mode's surface is a valid combinator rule of the editor stylesheet, and the inline background still wins).
        var host = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "Components", "DocumentEditor", "TmDocumentCanvasEngineHost.razor.css"));
        CssRules.Parse(host + ReadComponentCss(ChromeCss))
            .Where(rule => rule.Selectors.Any(selector => System.Text.RegularExpressions.Regex.IsMatch(selector, @"\.tm-document-canvas-engine(\[[^\]]*\])?$")))
            .Should().BeEmpty();
    }
}
