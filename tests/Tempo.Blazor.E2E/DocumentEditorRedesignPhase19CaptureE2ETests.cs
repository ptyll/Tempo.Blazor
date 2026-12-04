using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 19 (the phone surface of decision G2): screenshots for the UX review at 390 and 320 px, light AND dark - the image selected
/// with the short mini toolbar, the image sheet, the table sheet next to the mini toolbar's row button, and the View tab without the ruler and the block outline.
/// The object is selected through the engine's programmatic seam (a tap on the virtualized canvas is not deterministic on a phone). Gated by
/// <c>TM_WRITE_BASELINES</c>; the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-19/</c>. The behaviour is asserted in
/// <see cref="DocumentEditorPanelsResponsiveE2ETests"/> (<c>Phone_ImageSelection_*</c>, <c>Phone_TableCellSelection_*</c>, <c>Phone_ViewTab_And_Palette_*</c>).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase19CaptureE2ETests : BaselineGeneratorTestBase
{
    private static readonly (string Name, int Width, int Height)[] PhoneViewports = [("390", 390, 844), ("320", 320, 640)];
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-19");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("A selected image: the short mini toolbar over the page, then the image sheet with the wrapping, the alignment and the alternative text")]
    public async Task CaptureImageSelectionAndSheet()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync("exhibits-demo", width, height);
                await SetDemoDarkAsync(page, dark);
                var objectId = await page.Locator("[data-canvas-object]").First.GetAttributeAsync("data-object-id");
                await DocumentEditorPanelsResponsiveE2ETests.SelectObjectForCaptureAsync(page, objectId!);
                await Assertions.Expect(page.GetByTestId("document-image-wrap-panel")).ToBeVisibleAsync(new() { Timeout = 15_000 });
                await page.WaitForTimeoutAsync(500);
                await Shot(page, $"image-mini-toolbar-{name}-{theme}.png");
                await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
                await page.GetByTestId("document-mobile-properties").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-context-sheet")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(600);
                await Shot(page, $"image-sheet-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A caret in a table cell: the mini toolbar with the row buttons, then the table sheet with the alignment only")]
    public async Task CaptureTableSelectionAndSheet()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync("table-demo", width, height);
                await SetDemoDarkAsync(page, dark);
                await DocumentEditorPanelsResponsiveE2ETests.SelectFirstTableCellTextForCaptureAsync(page);
                await Assertions.Expect(page.GetByTestId("document-mini-table-row-after")).ToBeVisibleAsync(new() { Timeout = 15_000 });
                await page.WaitForTimeoutAsync(500);
                await Shot(page, $"table-mini-toolbar-{name}-{theme}.png");
                await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
                await page.GetByTestId("document-mobile-properties").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-context-sheet")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(600);
                await Shot(page, $"table-sheet-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The View tab of a phone: the zoom, the automatic zoom and the print entries, with no ruler and no block outline")]
    public async Task CaptureViewTab()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height);
                await SetDemoDarkAsync(page, dark);
                await page.GetByTestId("document-ribbon-tab-view").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-zoom-in")).ToBeAttachedAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(500);
                await Shot(page, $"view-tab-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The zoom pill of a phone: the fitted page with the pill, its menu, the text column fit, and after a real two-finger pinch")]
    public async Task CaptureZoomPillAndPinch()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height);
                await SetDemoDarkAsync(page, dark);
                await Assertions.Expect(page.GetByTestId("document-zoom-pill-button")).ToBeVisibleAsync(new() { Timeout = 15_000 });
                await Shot(page, $"zoom-pill-{name}-{theme}.png");
                await page.GetByTestId("document-zoom-pill-button").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await Shot(page, $"zoom-pill-menu-{name}-{theme}.png");
                await page.GetByTestId("document-zoom-pill-fit-text").ClickAsync();
                await page.WaitForTimeoutAsync(900);
                await Shot(page, $"fit-text-column-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    private async Task<IPage> OpenAsync(string documentId, int width, int height)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, true));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={documentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        return page;
    }

    private static async Task SetDemoDarkAsync(IPage page, bool dark)
    {
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
        }

        await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        await page.WaitForTimeoutAsync(450);
    }

    // The editor starts just below the demo's sticky top bar, the way a host that gives the editor the screen shows it.
    private static async Task Shot(IPage page, string fileName)
    {
        await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
        await page.WaitForTimeoutAsync(500);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png, FullPage = false });
    }
}
