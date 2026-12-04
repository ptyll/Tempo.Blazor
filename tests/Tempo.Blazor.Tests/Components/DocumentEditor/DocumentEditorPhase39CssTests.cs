using FluentAssertions;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 39 fix round: the stylesheet rules of the disabled header buttons (the quiet border, hover included) and of the disabled phone kebab rows (a STATIC reason
/// line under the label, the tooltip's "Label: " prefix not shown), and the core toolbar's disabled opacity on the token.
/// </summary>
public sealed class DocumentEditorPhase39CssTests
{
    private const string KebabItem = ".tm-document-editor__header-kebab-body .tm-document-editor__header-kebab-item[data-tm-reason][aria-disabled=\"true\"]";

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

    [Fact]
    public void ADisabledHeaderButton_HasTheQuietBorder_AlsoOnHover_AndTheFocusRingIsLeftAlone()
    {
        var css = DeCss("_document-editor.css");

        const string button = ".tm-document-editor__header-button[data-tm-reason][aria-disabled=\"true\"]";
        var body = RuleBody(css, button, button + ":hover");
        body.Should().Contain("border-color: var(--tm-border-color)").And.Contain("cursor: not-allowed");
        body.Should().NotContain("box-shadow", "the keyboard focus ring is a box-shadow and keeps working");
        body.Should().NotContain("outline");

        const string primary = ".tm-document-editor__header-button.tm-btn-primary[data-tm-reason][aria-disabled=\"true\"]";
        RuleBody(css, primary, primary + ":hover").Should().Contain("border-color: var(--tm-border-color)");
    }

    [Fact]
    public void ADisabledKebabRow_GrowsForAStaticReasonLine_WithTheQuietBorder()
    {
        var css = DeCss("_document-editor-sheets.css");

        var row = RuleBody(css, KebabItem, KebabItem + ":hover");
        row.Should().Contain("height: auto").And.Contain("flex-wrap: wrap").And.Contain("border-color: var(--tm-border-color)").And.Contain("cursor: not-allowed");

        var line = RuleBody(css, KebabItem + "[data-tm-reason] > .tm-toolbar-btn-reason");
        line.Should().Contain("position: static", "the reason is a line of the row, not a floating card").And.Contain("inline-size: 100%").And.Contain("overflow: visible").And.Contain("clip: auto");
        line.Should().Contain("color: var(--tm-text-secondary)").And.Contain("pointer-events: none");
    }

    [Fact]
    public void TheKebabReasonLine_DropsTheTooltipsLabelPrefix_AndItsBridge()
    {
        var css = DeCss("_document-editor-sheets.css");

        var hidden = RuleBody(
            css,
            KebabItem + "[data-tm-reason] > .tm-toolbar-btn-reason > [aria-hidden=\"true\"]",
            KebabItem + "[data-tm-reason] > .tm-toolbar-btn-reason::before");
        hidden.Should().Contain("display: none");
    }

    [Fact]
    public void TheCoreToolbar_DimsADisabledControl_WithTheOpacityToken()
    {
        var css = Css("src", "Tempo.Blazor", "wwwroot", "css", "components", "_toolbar.css");

        foreach (var line in css.Split('\n').Where(l => l.Contains(":disabled") || l.Contains("[aria-disabled=\"true\"]")))
        {
            line.Should().NotContain("opacity: 0.5", "a disabled control dims with var(--tm-opacity-disabled), not a literal: " + line.Trim());
        }

        css.Should().Contain(".tm-toolbar-btn:disabled { opacity: var(--tm-opacity-disabled)");
        css.Should().Contain("> :not(.tm-toolbar-btn-reason) { opacity: var(--tm-opacity-disabled); }");
    }
}
