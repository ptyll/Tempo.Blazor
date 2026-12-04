using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 40: the stylesheet side of the panel cosmetics - the page layout scroll cue, the image tabs that never wrap, the one footer of a
/// sheet and the reflow gutter token. Semantics only (selectors keyed on the published attributes, tokens, a declaration present), never pixels.
/// </summary>
public sealed class DocumentEditorPhase40CssTests
{
    private static string Css(params string[] segments)
        => File.ReadAllText(Path.Combine([FindRepositoryRoot(), .. segments])).Replace("\r\n", "\n");

    private static string DeCss(string file) => Css("src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", file);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    /// <summary>The declaration body of the rule whose selector LIST is exactly <paramref name="selectors"/>.</summary>
    private static string RuleBody(string css, params string[] selectors)
    {
        var header = string.Join(",\n", selectors) + " {";
        var start = css.IndexOf(header, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"the rule {string.Join(" | ", selectors)} exists");
        var open = start + header.Length;
        return css[open..css.IndexOf("\n}", open, StringComparison.Ordinal)];
    }

    private const string Body = ".tm-document-floating-panel__body";

    [Fact]
    public void TheScrollCue_FadesTheEdgeThatHidesContent_WithTheAlphaOfTheDedicatedMaskToken_AndKeepsAFocusedControlOutOfTheFade()
    {
        var css = DeCss("_document-editor-floating.css");

        var end = RuleBody(css, Body + "[data-scroll-end=\"true\"]");
        end.Should().Contain("mask-image: linear-gradient(to bottom, var(--tm-mask-opaque) calc(100% - var(--tm-space-8)), transparent)");
        var start = RuleBody(css, Body + "[data-scroll-start=\"true\"]");
        start.Should().Contain("mask-image: linear-gradient(to bottom, transparent, var(--tm-mask-opaque) var(--tm-space-8))");
        var both = RuleBody(css, Body + "[data-scroll-start=\"true\"][data-scroll-end=\"true\"]");
        both.Should().Contain("transparent").And.Contain("var(--tm-mask-opaque)");

        foreach (var rule in new[] { end, start, both })
        {
            rule.Should().NotMatchRegex("#[0-9a-fA-F]{3,8}", "the cue paints no colour literal");
            rule.Should().NotContain("rgb").And.NotContain("var(--tm-color-text)", "a themed colour is not the mask's opaque stop");
        }

        RuleBody(css, Body + ":is([data-scroll-start=\"true\"], [data-scroll-end=\"true\"])")
            .Should().Contain("scroll-padding-block: var(--tm-space-8)", "the browser scrolls a focused control into the clear part of the body");
    }

    [Fact]
    public void TheMaskToken_IsDeclaredOpaqueInTheTokenSheet_AndNeverThemed()
    {
        var tokens = Css("src", "Tempo.Blazor", "wwwroot", "css", "tokens.css");
        tokens.Should().MatchRegex(@"--tm-mask-opaque:\s*#000;");
        Css("src", "Tempo.Blazor", "wwwroot", "css", "tokens-dark.css").Should().NotContain("--tm-mask-opaque", "an alpha-only mask stop must stay opaque in every theme");
    }

    [Fact]
    public void ThePageLayoutPreview_StaysInViewBesideTheForm_InTheTwoColumnRule()
    {
        var css = DeCss("_document-editor-floating.css");
        var at = css.IndexOf(".tm-document-editor:not([data-layout=\"mobile\"]) .tm-document-page-layout__preview-card {", StringComparison.Ordinal);
        at.Should().BeGreaterThan(css.IndexOf("@container tm-doc-floating (width >= 640px)", StringComparison.Ordinal), "inside the two-column container rule");
        css[at..css.IndexOf("\n    }", at, StringComparison.Ordinal)].Should().Contain("position: sticky").And.Contain("inset-block-start: 0");
    }

    [Fact]
    public void TheImageTabs_NeverWrap_AndScrollSidewaysWhenTheyDoNotFit()
    {
        var css = DeCss("_document-editor-floating.css");

        var tabs = RuleBody(css, ".tm-document-image-panel__tabs");
        tabs.Should().Contain("flex-wrap: nowrap").And.Contain("overflow-x: auto");
        var tab = RuleBody(css, ".tm-document-image-panel__tab");
        tab.Should().Contain("white-space: nowrap").And.Contain("flex: 0 0 auto");

        // a phone's tabs give up their icons so three labels of three languages fit a 320 px sheet (keyed on the resolved layout, never on a viewport width)
        RuleBody(css, ".tm-document-editor[data-layout=\"mobile\"] .tm-document-image-panel__tab > svg").Should().Contain("display: none");
        css.Should().NotContain("@media (max-width");
    }

    [Fact]
    public void ASheetFooterThatConfirms_IsOneStackedFullWidthSet_AndTheOldLinkActionsRowIsGone()
    {
        var css = DeCss("_document-editor-floating.css");
        const string frame = ".tm-overlay-panel-sheet__content .tm-document-floating-panel__frame[data-footer-confirms=\"true\"]";

        RuleBody(css, frame + " .tm-document-floating-panel__footer").Should().Contain("flex-direction: column").And.Contain("align-items: stretch").And.Contain("safe-area-inset-bottom");
        RuleBody(css, frame + " .tm-document-floating-panel__footer > .tm-btn").Should().Contain("inline-size: 100%");
        css.Should().NotContain(".tm-document-link-form__actions", "the link's actions are the panel footer now");
    }

    [Fact]
    public void TheReflowGutter_IsATokenOnTheHost_AndAPhoneContainerTakesTheNarrowerStep()
    {
        var css = DeCss("_document-editor-canvas-chrome.css");

        css.Should().Contain("--tm-document-reflow-gutter: var(--tm-space-4);");
        var narrow = css[css.IndexOf("@container tm-doc-editor (width < 640px)", StringComparison.Ordinal)..];
        narrow[..narrow.IndexOf("\n}\n", StringComparison.Ordinal)].Should().Contain("--tm-document-reflow-gutter: var(--tm-space-3);");
    }
}
