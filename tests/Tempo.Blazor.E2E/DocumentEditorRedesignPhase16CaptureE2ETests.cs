using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 16 (real page thumbnails): screenshots for the UX review against the reference <c>document-editor--desktop.png</c> - the
/// whole editor and the navigation column at 1920 px, the print preview's page strip, the tablet Pages sheet and the static <c>Placeholder</c> mode, light AND
/// dark (the demo's own theme switch). ELEMENT shots. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-16/</c>. The behaviour is asserted in <see cref="DocumentEditorPageThumbnailsE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[TestCategory("DocumentEditor:PageThumbnails")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase16CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string LongDocumentId = "phase-22-canvas-performance";
    private const string ContractDocumentId = "contract-demo";

    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-16");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Desktop 1920: the editor and its navigation column (real thumbnails), light and dark")]
    public async Task CaptureDesktopNavigation()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=true&documentId={ContractDocumentId}", 1920, 1080);
            await SetDemoDarkAsync(page, dark);
            await UnfoldNavigationAsync(page);
            await WaitForPaintedAsync(page, "[data-region='nav']");
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page.Locator(".tm-document-editor").First, $"editor-{theme}.png");
            await ElementShot(page.Locator("[data-region='nav']").First, $"navigation-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The long document: a longer column of thumbnails with the active page framed, light and dark")]
    public async Task CaptureLongDocumentNavigation()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", 1920, 1080);
            await SetDemoDarkAsync(page, dark);
            await UnfoldNavigationAsync(page);
            await WaitForPaintedAsync(page, "[data-region='nav']");
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page.Locator("[data-region='nav']").First, $"navigation-long-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The print preview's page strip shows the same pictures, light and dark")]
    public async Task CapturePrintPreviewStrip()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=true&documentId={ContractDocumentId}", 1920, 1080);
            await SetDemoDarkAsync(page, dark);
            await ClickRibbonAsync(page, "document-ribbon-tab-view");
            await ClickRibbonAsync(page, "document-open-print-preview");
            await WaitForPaintedAsync(page, "[data-testid='document-print-preview-pages']");
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page.Locator("[data-testid='document-print-preview-pages']").First, $"print-preview-strip-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Tablet: the Pages tab of the side sheet, light and dark")]
    public async Task CaptureTabletPagesSheet()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", 900, 1000);
            await SetDemoDarkAsync(page, dark);
            await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
            await page.GetByTestId("document-side-panel-tab-pages").First.ClickAsync();
            await WaitForPaintedAsync(page, "[data-testid='document-side-panel']");
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page.Locator(".tm-document-editor").First, $"tablet-pages-sheet-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("PageThumbnailMode.Placeholder: the static paper cards, light and dark")]
    public async Task CapturePlaceholderMode()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport&pageThumbnails=placeholder", 1920, 1080);
            await SetDemoDarkAsync(page, dark);
            await UnfoldNavigationAsync(page);
            await page.WaitForTimeoutAsync(800);
            await ElementShot(page.Locator("[data-region='nav']").First, $"navigation-placeholder-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Phone: the Pages sheet of the 60+ page document (grid reflow, 2-digit labels), light and dark")]
    public async Task CapturePhonePagesSheet()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", 390, 844, touch: true);
            await SetDemoDarkAsync(page, dark);
            await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
            await page.GetByTestId("document-mobile-pages").ClickAsync();
            await WaitForPaintedAsync(page, "[data-testid='document-page-navigator']");
            await page.WaitForTimeoutAsync(600);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"phone-pages-sheet-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Keyboard focus: a non-active page and the active page, the ring outside the card frame, light and dark")]
    public async Task CaptureKeyboardFocus()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", 1920, 1080);
            await SetDemoDarkAsync(page, dark);
            await UnfoldNavigationAsync(page);
            await WaitForPaintedAsync(page, "[data-region='nav']");
            var items = page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']");
            await items.Nth(0).FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page.Locator("[data-region='nav']").First, $"navigation-focus-other-{theme}.png");
            await page.Keyboard.PressAsync("Home");
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page.Locator("[data-region='nav']").First, $"navigation-focus-active-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    private async Task<IPage> OpenAsync(string url, int width, int height, bool touch = false)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        return page;
    }

    private static async Task UnfoldNavigationAsync(IPage page)
    {
        var expand = page.GetByTestId("document-navigation-expand");
        if (await expand.CountAsync() > 0 && await expand.IsVisibleAsync())
        {
            await expand.ClickAsync();
        }
    }

    private static Task WaitForPaintedAsync(IPage page, string regionSelector)
        => WaitForPredicateAsync(page, $"() => document.querySelectorAll(\"{regionSelector} .tm-document-page-navigator__thumbnail[data-thumbnail-state='painted']\").length >= 1", 30_000);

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

    private static Task ElementShot(ILocator locator, string fileName)
        => locator.ScreenshotAsync(new LocatorScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, fileName),
            Type = ScreenshotType.Png,
        });
}
