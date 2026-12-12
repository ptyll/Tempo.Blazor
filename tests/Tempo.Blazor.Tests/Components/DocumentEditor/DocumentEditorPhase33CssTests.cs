using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign 146c7e1b, phase 33: the stylesheet rules of the page layout miniature (paper, inset text area, forced colors) and the page layout panel's height cap.</summary>
public sealed class DocumentEditorPhase33CssTests
{
    private static string Css(string file)
        => File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Tempo.Blazor.DocumentEditor", "wwwroot", "css", "components", file)).Replace("\r\n", "\n");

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
        var start = css.IndexOf("\n" + selector + " {", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"the rule {selector} exists");
        var open = css.IndexOf('{', start);
        return css[(open + 1)..css.IndexOf("\n}", open, StringComparison.Ordinal)];
    }

    [Fact]
    public void TheMiniature_IsPaper_WithAnInsetTextArea_NotAThemedSurfaceWithPercentPadding()
    {
        var css = Css("_document-editor-floating.css");

        var page = RuleBody(css, ".tm-document-page-layout__preview");
        page.Should().Contain("background: var(--tm-paper)").And.Contain("border: 1px solid var(--tm-paper-border)").And.Contain("position: relative").And.Contain("--tm-shadow-md");
        page.Should().NotContain("padding", "a vertical padding in % resolves against the WIDTH, so the top / bottom margins came out wrong");

        var text = RuleBody(css, ".tm-document-page-layout__preview-text");
        text.Should().Contain("position: absolute").And.Contain("inset: var(--tm-page-preview-margin-top").And.Contain("overflow: hidden");
    }

    [Fact]
    public void TheLines_ArePaperInkAtLowOpacity_AndShrinkInsteadOfSpilling()
    {
        var css = Css("_document-editor-floating.css");

        var line = RuleBody(css, ".tm-document-page-layout__preview-line");
        line.Should().Contain("background: var(--tm-paper-ink-muted)").And.Contain("opacity: 0.35").And.Contain("flex: 0 1").And.Contain("min-block-size: 1px");
        RuleBody(css, ".tm-document-page-layout__preview-column").Should().Contain("overflow: hidden");
    }

    [Fact]
    public void TheMiniature_ForcedColors_TakesItsOwnSystemColours()
    {
        var css = Css("_document-editor-floating.css");
        var block = css[css.IndexOf("@media (forced-colors: active) {\n    .tm-document-page-layout__preview,", StringComparison.Ordinal)..];

        block.Should().Contain("forced-color-adjust: none").And.Contain("background: Canvas").And.Contain("background: CanvasText");
    }

    [Fact]
    public void ThePageLayoutPanel_MayUseMoreOfATallWindow_BeforeItsBodyScrolls()
    {
        var css = Css("_document-editor-floating.css");

        RuleBody(css, ".tm-overlay-panel.tm-document-floating-panel").Should().Contain("max-block-size: min(40rem");
        RuleBody(css, ".tm-overlay-panel.tm-document-floating-panel--tall").Should().Contain("max-block-size: min(52rem, calc(100dvh - var(--tm-space-8)))");
    }
}
