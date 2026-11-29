using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign 146c7e1b, phase 25 (UX review): the stylesheet rules of the overlay polish - the object card is flat, the table grid is centred, finger-sized on a phone and shows its keyboard cell, the narrow inspector keeps a gap between its tabs.</summary>
public sealed class DocumentEditorPhase25CssTests
{
    private static string Css(string file)
        => File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", file));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static string RuleBody(string css, string selector)
    {
        var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"the rule {selector} exists");
        var open = css.IndexOf('{', start);
        return css[(open + 1)..css.IndexOf('}', open)];
    }

    [Fact]
    public void TheObjectCard_HoldsAFlatPanel_NotASecondCard()
    {
        var body = RuleBody(Css("_document-editor.css"), ".tm-document-editor__mini-toolbar--object .tm-document-image-wrap-panel");

        body.Should().Contain("background: transparent").And.Contain("border: 0").And.Contain("box-shadow: none").And.Contain("padding: var(--tm-space-1)");
    }

    [Fact]
    public void TheTableGrid_IsCentredInItsPanel_AndTheKeyboardCellWearsTheFocusRing()
    {
        var css = Css("_document-editor-toolbar.css");

        RuleBody(css, ".tm-document-table-grid-picker").Should().Contain("inline-size: fit-content").And.Contain("margin-inline: auto");
        var focus = RuleBody(css, ".tm-document-table-grid-picker__cell--focus");
        focus.Should().Contain("box-shadow: var(--tm-focus-ring)").And.Contain("position: relative").And.Contain("z-index: 1");
        RuleBody(css, ".tm-document-table-grid-picker__cell--highlighted").Should().NotContain("box-shadow");
    }

    [Fact]
    public void TheTableGrid_InABottomSheet_IsTenFlexibleSquareColumns()
    {
        var css = Css("_document-editor-toolbar.css");

        RuleBody(css, ".tm-overlay-panel-sheet__content .tm-document-table-grid-picker__row").Should().Contain("grid-template-columns: repeat(10, minmax(0, 1fr))");
        RuleBody(css, ".tm-overlay-panel-sheet__content .tm-document-table-grid-picker__cell").Should().Contain("aspect-ratio: 1");
    }

    [Fact]
    public void TheNarrowInspector_KeepsAGapBetweenItsTabs_AndGivesTheRoomBackThroughTheHeader()
    {
        var css = Css("_document-editor.css");
        var start = css.IndexOf("@container tm-doc-panel (width < 23rem) {", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0);
        var block = css.Substring(start, 900);

        block.Should().Contain("__tabs {\n        gap: var(--tm-space-1);").And.Contain("__header {").And.Contain("padding-inline: var(--tm-space-1)");
        block.Should().NotContain("gap: 0;");
    }
}
