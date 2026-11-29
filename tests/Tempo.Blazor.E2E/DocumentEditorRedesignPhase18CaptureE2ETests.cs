using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 18 (editor behaviour): screenshots for the UX review - a centred and a right aligned table cell with the caret at its text, the
/// status bar after a find query, the View tab of a comparison with the page-surface commands disabled, the relative save time in the header, the keyboard focus
/// ring of the page, the image toolbar of an image near the top, the version dialog with its intro and hints, and the mini toolbar's colour glyphs. Light AND dark
/// (the demo's own theme switch) where the surface has its own colours. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-18/</c>. The behaviour is asserted in <see cref="DocumentEditorRedesignPhase18E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase18CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ContractDocumentId = "contract-demo";
    private const string TableDocumentId = "phase-14-canvas-tables";
    private const string ImageDocumentId = "phase-15-canvas-images";

    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-18");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("A centred cell with the caret at its text, and the whole table (the header cells are visible again), light and dark")]
    public async Task CaptureAlignedTableCells()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={TableDocumentId}&showToolbar=true&preferLocalDraft=false&pageFit=off", 1440, 1000);
            await SetDemoDarkAsync(page, dark);
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-table-cell][data-cell-id=\"canvas-table-phase14-c-state\"]')", 30_000);
            var text = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const r = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => n.getAttribute('data-canvas-text') === 'Rendered').getBoundingClientRect();
                    return { x: (r.left + r.right) / 2, y: (r.top + r.bottom) / 2 };
                }
                """);
            await page.Mouse.ClickAsync((float)text.GetProperty("x").GetDouble(), (float)text.GetProperty("y").GetDouble());
            await page.Keyboard.PressAsync("End");
            await page.WaitForTimeoutAsync(500);
            await Shot(page, $"table-centered-cell-caret-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The status bar after a find query keeps its page and word count, with the find panel open")]
    public async Task CaptureStatusBarAfterFind()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync(BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}"), 1440, 1000);
            await SetDemoDarkAsync(page, dark);
            await page.GetByTestId("document-canvas-engine-host").ClickAsync();
            await page.Keyboard.PressAsync("Control+F");
            await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.GetByTestId("document-find-input").FillAsync("the");
            await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(1_200);
            await Shot(page, $"find-status-bar-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The View tab while a comparison is shown: ruler, blocks and non-printing characters disabled with their reason; the header saved time is relative")]
    public async Task CaptureViewTabInComparison()
    {
        // The demo keeps created versions for the whole host run, so the two versions are created ONCE
        // and the comparison is shot in both themes on the same page (a second CreateTwoVersionsAsync
        // would duplicate the "Draft" / "Final" entries and break the strict locators).
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1600, 900);
        await DocumentEditorRedesignPhase7E2ETests.CreateTwoVersionsAsync(page);
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Draft").GetByTestId("document-version-diff-base").ClickAsync();
        await DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, "Final").GetByTestId("document-version-diff-compare").ClickAsync();
        await page.GetByTestId("document-version-show-diff").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-diff-viewer")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        foreach (var (dark, theme) in Themes)
        {
            await SetDemoDarkAsync(page, dark);
            await page.GetByTestId("document-toggle-ruler").HoverAsync();
            await page.WaitForTimeoutAsync(900);
            await Shot(page, $"view-tab-comparison-{theme}.png");
        }
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The keyboard focus ring of the page (Tab into the canvas) next to the mouse state (no ring)")]
    public async Task CaptureFocusRing()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            var point = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const r = document.querySelector('[data-canvas-text-rect]').getBoundingClientRect();
                    return { x: r.left + Math.min(8, r.width / 2), y: r.top + r.height / 2 };
                }
                """);
            await page.Mouse.ClickAsync((float)point.GetProperty("x").GetDouble(), (float)point.GetProperty("y").GetDouble());
            await page.WaitForTimeoutAsync(400);
            await Shot(page, $"focus-mouse-{theme}.png");

            await page.GetByTestId("document-ribbon-tab-home").FocusAsync();
            for (var step = 0; step < 120; step++)
            {
                await page.Keyboard.PressAsync("Tab");
                if (await page.EvaluateAsync<bool>("() => document.activeElement?.getAttribute('data-testid') === 'document-canvas-hidden-input'"))
                {
                    break;
                }
            }

            await page.WaitForTimeoutAsync(400);
            await Shot(page, $"focus-keyboard-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("An image near the top of the page: the floating image toolbar sits below the sticky ribbon, and the mini toolbar's colour buttons carry the ribbon's glyphs")]
    public async Task CaptureImageToolbarAndColourGlyphs()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 1440, 760);
            await SetDemoDarkAsync(page, dark);
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-object][data-object-id]')", 30_000);
            await page.EvaluateAsync("""
                () => {
                    const image = document.querySelector('[data-canvas-object][data-object-id]');
                    const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                    window.scrollBy(0, image.getBoundingClientRect().top - (ribbon.bottom + 60));
                }
                """);
            await page.WaitForTimeoutAsync(500);
            var rect = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect();
                    return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
                }
                """);
            await page.Mouse.ClickAsync((float)rect.GetProperty("x").GetDouble(), (float)rect.GetProperty("y").GetDouble());
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-mini-toolbar\"]')?.getClientRects().length > 0", 15_000);
            await page.WaitForTimeoutAsync(600);
            await Shot(page, $"image-toolbar-near-top-{theme}.png");
            await page.Context.CloseAsync();
        }

        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            await page.EvaluateAsync("() => window.scrollTo(0, 0)");
            await page.Mouse.DblClickAsync(
                (float)(await page.EvaluateAsync<double>("() => { const r = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => (n.getAttribute('data-canvas-text') || '').trim().length > 3).getBoundingClientRect(); return r.left + 12; }")),
                (float)(await page.EvaluateAsync<double>("() => { const r = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => (n.getAttribute('data-canvas-text') || '').trim().length > 3).getBoundingClientRect(); return (r.top + r.bottom) / 2; }")));
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-mini-toolbar\"]')?.getClientRects().length > 0", 15_000);
            await page.WaitForTimeoutAsync(500);
            await Shot(page, $"mini-toolbar-colour-glyphs-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The version dialog with its intro line and the hint under each field, light and dark")]
    public async Task CaptureVersionDialog()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1600, 900);
            await SetDemoDarkAsync(page, dark);
            await OpenInspectorTabAsync(page, "versions");
            await page.GetByTestId("document-version-create-open").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-version-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await Assertions.Expect(page.GetByTestId("document-version-intro")).ToBeVisibleAsync();
            await page.WaitForTimeoutAsync(600);
            await Shot(page, $"version-dialog-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    private async Task<IPage> OpenAsync(string url, int width, int height)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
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

    private static Task Shot(IPage page, string fileName)
        => page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png });
}
