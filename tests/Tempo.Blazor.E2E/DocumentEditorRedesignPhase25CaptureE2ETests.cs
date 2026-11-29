using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 25: screenshots for the UX review - the table grid inside a 900 px window, the image card in three positions (below the image, beside it, and - with the Image inspector open - the one-row card ABOVE it), the zoom pill's
/// keyboard focus, the review markers at the fitted scale and the docked inspector's text tabs, at 1440 / 1048, 820 and 390, light AND dark. Gated by
/// <c>TM_WRITE_BASELINES</c>; the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-25/</c>. The behaviour is asserted in
/// <see cref="DocumentEditorRedesignPhase25E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase25CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-25");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The table grid popup inside the window: flipped above its trigger at 1440 x 900, a bottom sheet on a phone")]
    public async Task CaptureTableGrid()
    {
        foreach (var (name, width, height, touch) in new[] { ("1440", 1440, 900, false), ("1048", 1048, 800, false), ("820", 820, 1180, true), ("390", 390, 844, true) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", width, height, touch, dark);
                await page.GetByTestId("document-ribbon-tab-insert").ClickAsync();
                var table = page.Locator("button[data-testid='document-toolbar-table']:visible");
                if (await table.CountAsync() > 0)
                {
                    await table.First.ClickAsync();
                }
                else
                {
                    await ClickPopupItemAsync(page, "document-toolbar-table", "Table");
                }

                await Assertions.Expect(page.GetByTestId("document-table-grid-picker")).ToBeVisibleAsync(new() { Timeout = 10_000 });
                await page.WaitForTimeoutAsync(400);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"table-grid-{name}-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The image card below the image, beside it, and - with the Image inspector open - as the one-row card above it (the full card needs about 420 px above the image, the demo image has about 240)")]
    public async Task CaptureImageCardPositions()
    {
        foreach (var (position, offset, closeInspector, height, imageIndex) in new[] { ("below", 60.0, true, 900, 0), ("beside", 400.0, true, 1000, 0), ("inspector", 60.0, false, 900, 0) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 1440, height, false, dark);
                await page.EvaluateAsync("idx => { window.__p25Pick = () => { const all = [...document.querySelectorAll('[data-canvas-object][data-object-id]')]; return all[Math.min(idx, all.length - 1)]; }; }", imageIndex);
                await page.EvaluateAsync("""
                    offset => {
                        const image = window.__p25Pick();
                        const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                        const r = image.getBoundingClientRect();
                        const wanted = offset >= 0 ? ribbon.bottom + offset : window.innerHeight - r.height - 24;
                        window.scrollBy(0, r.top - wanted);
                    }
                    """, offset);
                await page.WaitForTimeoutAsync(500);
                var center = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                    () => {
                        const r = window.__p25Pick().getBoundingClientRect();
                        const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                        return { x: r.left + r.width / 2, y: Math.max(r.top, ribbon.bottom + 4) + Math.min(r.height, window.innerHeight - r.top) / 4 };
                    }
                    """);
                await page.Mouse.ClickAsync((float)center.GetProperty("x").GetDouble(), (float)center.GetProperty("y").GetDouble());
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 15_000);
                if (closeInspector)
                {
                    await page.GetByTestId("document-side-panel-context-close").ClickAsync();
                    if (await page.GetByTestId("document-side-panel-close").CountAsync() > 0)
                    {
                        await page.GetByTestId("document-side-panel-close").ClickAsync();
                    }
                }

                await page.WaitForTimeoutAsync(900);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-card-{position}-1440-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
                await page.Context.CloseAsync();
            }
        }

        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 1048, 800, false, dark);
            await page.EvaluateAsync("""
                () => {
                    const image = document.querySelector('[data-canvas-object][data-object-id]');
                    const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                    window.scrollBy(0, image.getBoundingClientRect().top - (ribbon.bottom + 60));
                }
                """);
            await page.WaitForTimeoutAsync(500);
            var center = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => { const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + Math.min(r.height, 200) / 2 }; }
                """);
            await page.Mouse.ClickAsync((float)center.GetProperty("x").GetDouble(), (float)center.GetProperty("y").GetDouble());
            await page.WaitForTimeoutAsync(1200);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-card-below-1048-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The phone zoom pill menu as it opens (the focus ring on the CHECKED entry) and after an arrow moved the focus")]
    public async Task CaptureZoomPillKeyboardFocus()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 390, 844, true, dark);
            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-zoom-pill-fit-page'", 5_000);
            await page.WaitForTimeoutAsync(300);
            await ShotAsync(page, $"zoom-pill-open-focus-checked-390-{theme}.png");
            await page.Keyboard.PressAsync("ArrowDown");
            await page.WaitForTimeoutAsync(300);
            await ShotAsync(page, $"zoom-pill-keyboard-390-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The review markers at the fitted scale of a phone and a tablet: each sits on its text")]
    public async Task CaptureMarkersAtTheFittedScale()
    {
        foreach (var (name, width, height) in new[] { ("390", 390, 844), ("820", 820, 1180), ("1048", 1048, 800) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", width, height, true, dark);
                await page.EvaluateAsync("""
                    () => {
                        const marker = document.querySelector('[data-testid="document-canvas-revision-marker"]');
                        const r = marker.getBoundingClientRect();
                        window.scrollBy(0, r.top - window.innerHeight / 2);
                    }
                    """);
                await page.WaitForTimeoutAsync(600);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"markers-fitted-{name}-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The docked inspector's header: one row of text tabs with a gap between them, every tab whole, the close button beside, the Revisions tab active")]
    public async Task CaptureDockedInspectorTabs()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await OpenInspectorTabAsync(page, "revisions");
            await page.WaitForTimeoutAsync(500);
            // the whole header (tabs AND the close button), so a tab squeezed against the button shows
            var tabs = page.Locator("[data-testid='document-side-panel'] .tm-document-side-panel__header").First;
            await tabs.ScrollIntoViewIfNeededAsync();
            await tabs.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"inspector-tabs-docked-1600-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    private async Task<IPage> OpenAsync(string url, int width, int height, bool touch, bool dark)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark && await page.Locator("[data-testid='theme-toggle']:visible").CountAsync() > 0)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
            await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
            await page.WaitForTimeoutAsync(450);
        }

        return page;
    }

    private static async Task ShotAsync(IPage page, string fileName)
    {
        await page.EvaluateAsync("() => { document.querySelector('.tm-document-editor')?.scrollIntoView({ block: 'start', behavior: 'instant' }); window.scrollBy({ top: -72, behavior: 'instant' }); }");
        await page.WaitForTimeoutAsync(500);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, fileName), Type = ScreenshotType.Png, FullPage = false });
    }
}
