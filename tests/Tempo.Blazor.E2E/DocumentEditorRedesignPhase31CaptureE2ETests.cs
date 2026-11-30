using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 31 (decision <c>DE-PHONE-READING-REFLOW</c>): the reading reflow of a phone, for the UX review against the mobile mockups
/// (<c>output/imagegen/tempo-reimagined/Tempo.Blazor.DocumentEditor</c>) at 390 and 320 px, light AND dark - the reflow default, Fit page (today's scaled A4 page), a find result, a table and a
/// picture - plus a tablet (820) and a desktop (1440) control that must look exactly as before. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-31/</c>. The behaviour is asserted in <see cref="DocumentEditorRedesignPhase31E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase31CaptureE2ETests : BaselineGeneratorTestBase
{
    private static readonly (string Name, int Width, int Height)[] PhoneViewports = [("390", 390, 844), ("320", 320, 640)];
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-31");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The reflow default of a phone and Fit page (today's scaled A4 page) after the zoom pill")]
    public async Task CaptureReflowDefaultAndFitPage()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
                await SetDemoDarkAsync(page, dark);
                await WaitForReflowAsync(page, on: true);
                await Shot(page, $"reflow-default-{name}-{theme}.png");
                await page.GetByTestId("document-zoom-pill-button").ClickAsync();
                await Assertions.Expect(page.GetByTestId("document-zoom-pill-reflow")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(300);
                await Shot(page, $"zoom-pill-menu-{name}-{theme}.png");
                await page.GetByTestId("document-zoom-pill-fit-page").ClickAsync();
                await WaitForReflowAsync(page, on: false);
                await page.WaitForTimeoutAsync(1200);
                await Shot(page, $"fit-page-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A find result in the reflow: the active match highlighted on the text")]
    public async Task CaptureFindResult()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
                await SetDemoDarkAsync(page, dark);
                await WaitForReflowAsync(page, on: true);
                await CanvasInteropBridge.EvaluateAsync<string>(page,
                    """
                    () => {
                        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                        const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                        return window.__tmCanvasInterop.execCommand(handle, 'find', JSON.stringify({ query: 'text' }));
                    }
                    """);
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-search-active\"]') !== null", 10_000);
                await page.WaitForTimeoutAsync(900);
                await Shot(page, $"find-result-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The find sheet of a phone over the reflow: the query, the counter and the results (the document highlight is in find-result)")]
    public async Task CaptureFindSheet()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height, touch: true);
                await SetDemoDarkAsync(page, dark);
                await WaitForReflowAsync(page, on: true);
                await page.GetByTestId("document-header-search").ClickAsync();
                await page.GetByTestId("document-find-input").FillAsync("text");
                await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(600);
                await Shot(page, $"find-sheet-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A table wider than the column: the columns scale to the text column and the cells wrap")]
    public async Task CaptureTable()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync("table-demo", width, height, touch: true);
                await SetDemoDarkAsync(page, dark);
                await WaitForReflowAsync(page, on: true);
                await CenterAsync(page, "[data-canvas-table-cell]");
                await Shot(page, $"table-{name}-{theme}.png", scrollEditorToTop: false);
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A picture in the reflow: inline, never wider than the text column")]
    public async Task CaptureImage()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync("exhibits-demo", width, height, touch: true);
                await SetDemoDarkAsync(page, dark);
                await WaitForReflowAsync(page, on: true);
                await CenterAsync(page, "[data-canvas-object]");
                await Shot(page, $"image-{name}-{theme}.png", scrollEditorToTop: false);
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("A tablet (820) and a desktop (1440) control: the paged page exactly as before the reflow existed")]
    public async Task CaptureTabletAndDesktopControl()
    {
        foreach (var (name, width, height, touch) in new[] { ("820", 820, 1180, true), ("1440", 1440, 900, false) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync(RevisionsDocumentId, width, height, touch);
                await SetDemoDarkAsync(page, dark);
                await page.WaitForTimeoutAsync(900);
                await Shot(page, $"control-{name}-{theme}.png");
                await page.Context.CloseAsync();
            }
        }
    }

    private async Task<IPage> OpenAsync(string documentId, int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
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

    private static Task WaitForReflowAsync(IPage page, bool on)
        => WaitForPredicateAsync(
            page,
            $"() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-reflow') === '{(on ? "true" : "false")}'",
            20_000);

    private static async Task CenterAsync(IPage page, string selector)
    {
        await page.EvaluateAsync("selector => document.querySelector(selector)?.scrollIntoView({ block: 'center', behavior: 'instant' })", selector);
        await page.WaitForTimeoutAsync(700);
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
    private static async Task Shot(IPage page, string fileName, bool scrollEditorToTop = true)
    {
        if (scrollEditorToTop)
        {
            await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
            await page.WaitForTimeoutAsync(500);
        }

        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png, FullPage = false });
    }
}
