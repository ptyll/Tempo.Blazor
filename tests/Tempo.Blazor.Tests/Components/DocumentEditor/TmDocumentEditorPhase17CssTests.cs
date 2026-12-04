using System.Text.RegularExpressions;
using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 17: Replace is the find panel's sticky footer in the docked inspector, the tablet side sheet and the phone sheet; a result
/// card prints its page. Semantic checks (selectors, declarations, tokens), never pixels - the measuring spec is
/// <c>DocumentEditorRedesignPhase6E2ETests.Find_ReplaceFooter_StaysVisibleWhileAThirtyResultListScrolls</c>.
/// </summary>
public sealed class TmDocumentEditorPhase17CssTests
{
    private static string ReadFindCss()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return File.ReadAllText(Path.Combine(directory!.FullName, "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", "_document-editor-find.css"));
    }

    private static string StripComments(string css) => Regex.Replace(css, @"/\*.*?\*/", " ", RegexOptions.Singleline);

    private static string Body(string selector)
    {
        var bodies = new List<string>();
        foreach (Match match in Regex.Matches(StripComments(ReadFindCss()), @"([^{}]+)\{([^{}]*)\}"))
        {
            var prelude = match.Groups[1].Value.Trim();
            if (!prelude.StartsWith('@') && prelude.Split(',').Select(candidate => candidate.Trim()).Contains(selector))
            {
                bodies.Add(match.Groups[2].Value);
            }
        }

        return string.Concat(bodies);
    }

    [Fact]
    public void ReplaceFooter_IsStickyToTheBottomOfTheScroller_OnTheSurfaceToken_WithARule()
    {
        var footer = Body(".tm-document-find-panel__footer");

        footer.Should().Contain("position: sticky");
        footer.Should().Contain("inset-block-end: 0");
        footer.Should().Contain("background: var(--tm-color-surface)", "the results scroll UNDER it, so it paints a surface");
        footer.Should().Contain("border-block-start: 1px solid var(--tm-color-border-subtle)");
        footer.Should().Contain("z-index: 1");
        Body(".tm-document-find-panel__replace-toggle").Should().Contain("min-height: 2rem");
    }

    [Fact]
    public void FrameOffsets_ComeFromOneLocalVariable_NotFromRepeatedLiterals()
    {
        // The body pads by the frame padding and the footer reaches over exactly it: one variable, three consumers.
        Body(".tm-document-find-panel").Should().Contain("--tm-document-find-frame-padding: var(--tm-space-4)");
        Body(".tm-overlay-panel-sheet__content .tm-document-find-panel").Should().Contain("--tm-document-find-frame-padding: var(--tm-drawer-body-padding, var(--tm-space-5))");
        Body(".tm-document-find-panel__body").Should().Contain("var(--tm-document-find-frame-padding)");
        var footer = Body(".tm-document-find-panel__footer");
        footer.Should().Contain("margin-inline: calc(var(--tm-document-find-frame-padding) * -1)");
        footer.Should().Contain("margin-block-end: calc(var(--tm-document-find-frame-padding) * -1)");
        footer.Should().Contain("padding: var(--tm-space-1) var(--tm-document-find-frame-padding) var(--tm-space-2)");
    }

    [Fact]
    public void ReplaceFooter_InASheet_ReachesTheDrawerBody_AndGivesItsPaddingBack()
    {
        // A sticky element binds to the NEAREST overflow ancestor: the floating panel body that only wraps the find panel must stop being one.
        Body(".tm-overlay-panel-sheet__content .tm-document-floating-panel__body:has(> .tm-document-find-panel)").Should().Contain("overflow: visible");

        var sheetFooter = Body(".tm-overlay-panel-sheet__content .tm-document-find-panel__footer");
        sheetFooter.Should().Contain("inset-block-end: calc(var(--tm-document-find-frame-padding) * -1)", "a sticky offset is measured from the scroller's content edge");
        sheetFooter.Should().Contain("margin-block-end: calc((var(--tm-document-find-frame-padding) + var(--tm-space-4)) * -1)");
    }

    [Fact]
    public void ReplaceFooter_ScrollsWithTheContent_InAVeryShortFrame()
    {
        Body(".tm-document-find-panel[data-short-frame=\"true\"] .tm-document-find-panel__footer").Should().Contain("position: static");
    }

    [Fact]
    public void ExpandedReplace_IsOneRow_AndStacksOnlyInANarrowPanel()
    {
        Body(".tm-document-find-panel__replace").Should().Contain("grid-template-columns: minmax(0, 1fr) auto");
        Body(".tm-document-find-panel__body").Should().Contain("container-type: inline-size").And.Contain("container-name: tm-find");
        var css = StripComments(ReadFindCss());
        css.Should().Contain("@container tm-find (width < 20rem)");
        Regex.Match(css, @"@container tm-find \(width < 20rem\)\s*\{(?<body>.*?)\n\}", RegexOptions.Singleline).Groups["body"].Value
            .Should().Contain(".tm-document-find-panel__replace-actions").And.Contain("repeat(2, minmax(0, 1fr))");
    }

    [Fact]
    public void Options_AreCompactWrappingRows_WithACentredLabel_AndAThemedCheckbox()
    {
        Body(".tm-document-find-panel__options").Should().Contain("flex-wrap: wrap").And.Contain("gap: var(--tm-space-1) var(--tm-space-4)");
        var check = Body(".tm-document-find-panel__options .tm-document-inspector-form__check");
        check.Should().Contain("align-items: center").And.Contain("min-height: 1.75rem");
        var box = Body(".tm-document-find-panel__options .tm-document-inspector-form__check > input");
        box.Should().Contain("accent-color: var(--tm-color-primary)").And.Contain("color-scheme: light dark");
    }

    [Fact]
    public void Options_KeepTheFingerSizedRow_OnACoarsePointer()
    {
        var coarse = string.Concat(Regex.Matches(StripComments(ReadFindCss()), @"@media \(pointer: coarse\)\s*\{(?<body>.*?)\n\}", RegexOptions.Singleline).Select(match => match.Groups["body"].Value));
        coarse.Should().Contain(".tm-document-find-panel__options .tm-document-inspector-form__check").And.Contain("min-height: var(--tm-touch-target)");
    }

    [Fact]
    public void Scope_IsOneRow_WhenThePanelIsWideEnough()
    {
        Regex.Match(StripComments(ReadFindCss()), @"@container tm-find \(width >= 20rem\)\s*\{(?<body>.*?)\n\}", RegexOptions.Singleline).Groups["body"].Value
            .Should().Contain(".tm-document-find-panel__scope-field").And.Contain("grid-template-columns: auto minmax(0, 1fr)");
    }

    [Fact]
    public void ResultCard_PutsThePageInATrailingColumn_WhenWide_AndUnderTheSentence_WhenNarrow()
    {
        var narrow = Body(".tm-document-find-panel__result-page");
        narrow.Should().Contain("grid-column: 2", "narrow: under the sentence");
        narrow.Should().Contain("color: var(--tm-color-text-muted)").And.Contain("font-size: var(--tm-font-size-xs)");
        Body(".tm-document-find-panel__result").Should().Contain("row-gap: 0");

        var all = StripComments(ReadFindCss());
        all.Should().Contain("grid-template-columns: 1.5rem minmax(0, 1fr) auto");
        all.Should().Contain("white-space: nowrap");
        all.Should().Contain("text-align: end");
    }

    [Fact]
    public void Match_DoesNotSplitAWord_NoInlinePadding_ASpreadShadowInstead()
    {
        var match = Body(".tm-document-find-panel__match");
        match.Should().Contain("padding-inline: 0");
        match.Should().Contain("box-shadow: 0 0 0 var(--tm-space-0-5) var(--tm-document-highlight-match)");
        match.Should().Contain("border-radius: var(--tm-radius-xs)");
    }

    [Fact]
    public void ResultFocusRing_IsInside_AndNotTheActiveTint()
    {
        var focus = Body(".tm-document-find-panel__result:focus-visible");
        focus.Should().Contain("outline: var(--tm-space-0-5) solid var(--tm-color-primary)").And.Contain("outline-offset: calc(var(--tm-space-0-5) * -1)");
        Body(".tm-document-find-panel__result--active").Should().Contain("background: var(--tm-color-primary-subtle)").And.NotContain("outline");
    }

    [Fact]
    public void TheOldDividerRule_IsGone_TheFooterHasItsOwnRule()
    {
        ReadFindCss().Should().NotContain("tm-document-find-panel__divider");
    }
}
