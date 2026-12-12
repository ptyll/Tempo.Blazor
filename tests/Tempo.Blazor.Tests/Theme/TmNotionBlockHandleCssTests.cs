using FluentAssertions;

namespace Tempo.Blazor.Tests.Theme;

/// <summary>
/// Plan 48c82ec9 Fáze 7 / TG-028 — the Notion block handle stays inside the page content box on a
/// narrow container (inner padding via <c>@container</c>) and remains a 44 px touch target.
/// </summary>
public sealed class TmNotionBlockHandleCssTests
{
    private static string Package(params string[] parts) =>
        Path.Combine(new[] { ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.NotionEditor" }.Concat(parts).ToArray());

    private static string Css(params string[] parts) => ThemeCss.StripComments(File.ReadAllText(Package(parts)));

    [Fact]
    public void VariablesFile_DoesNotDeclareTheHandleReserveToken()
    {
        var variables = Css("wwwroot", "css", "components", "_notion-variables.css");

        variables.Should().NotContain("--tm-notion-handle-reserve");
    }

    [Fact]
    public void PageContent_IsASizeContainer_WithInnerPaddingForTheHandle()
    {
        var page = Css("Components", "NotionEditor", "Page", "TmNotionPage.razor.css");

        page.Should().Contain("container-type: inline-size");
        page.Should().Contain("container-name: tm-notion-page");
        page.Should().Contain("@container tm-notion-page");
        page.Should().Contain("--tm-notion-handle-reserve");
        page.Should().Contain("max(var(--tm-notion-page-padding-x)");
        page.Should().Contain("var(--tm-notion-handle-reserve, calc((3 * var(--tm-space-6)) + (2 * var(--tm-space-0-5)) + var(--tm-space-1)))");
        page.Should().Contain("var(--tm-notion-handle-reserve, calc((3 * var(--tm-touch-target)) + (2 * var(--tm-space-0-5)) + var(--tm-space-1)))");
        page.Should().Contain("var(--tm-notion-handle-reserve, calc(var(--tm-space-6) + var(--tm-space-1)))");
        page.Should().Contain("var(--tm-notion-handle-reserve, calc(var(--tm-touch-target) + var(--tm-space-1)))");
        page.Should().Contain("@media (pointer: coarse)");
        page.Should().NotContain("var(--tm-touch-target) * 3");
        page.Should().NotContain("--tm-notion-handle-reserve:");
        page.Should().Contain("padding-inline-start");
    }

    [Fact]
    public void HandleButtons_GrowToTheTouchTarget()
    {
        var handle = Css("Components", "NotionEditor", "Blocks", "TmNotionBlockHandle.razor.css");

        handle.Should().Contain("min-inline-size: var(--tm-space-6)");
        handle.Should().Contain("min-block-size: var(--tm-space-6)");
        handle.Should().Contain("@media (pointer: coarse)");
        handle.Should().Contain("min-inline-size: var(--tm-touch-target)");
        handle.Should().Contain("min-block-size: var(--tm-touch-target)");
        handle.Should().Contain("@container tm-notion-page (max-width: 640px)");
        handle.Should().Contain(".tm-notion-handle__add");
        handle.Should().Contain(".tm-notion-handle__btn");
        handle.Should().Contain(".tm-notion-handle__drag");
        handle.Should().Contain("inset-inline-end: 100%");
        handle.Should().NotContain("right:100%");
        handle.Should().NotContain("width:           22px");
        handle.Should().NotContain("height:          22px");
    }

    [Fact]
    public void SheetMenus_CapHeightSoTheyStayInTheViewport()
    {
        var menus = Css("wwwroot", "css", "components", "_notion-floating-menus.css");

        menus.Should().Contain(".tm-overlay-panel-sheet__content > .tm-notion-floating-menu__body.tm-notion-slash");
        menus.Should().Contain(".tm-overlay-panel-sheet__content > .tm-notion-floating-menu__body.tm-notion-ctx-panel");
        menus.Should().Contain("max-height: min(60dvh, calc(100dvh - 12rem))");
        menus.Should().Contain("overflow-y: auto");
    }

    [Fact]
    public void Handle_DoesNotClipAtThePageEdge()
    {
        var page = Css("Components", "NotionEditor", "Page", "TmNotionPage.razor.css");
        var block = Css("Components", "NotionEditor", "Blocks", "TmNotionBlock.razor.css");

        page.Should().NotContain(".tm-notion-page__content {\n    overflow: hidden");
        block.Should().NotContain(".tm-notion-block {\n    overflow: hidden");
    }
}
