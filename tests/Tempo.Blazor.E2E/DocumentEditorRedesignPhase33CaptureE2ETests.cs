using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 33: screenshots of the UX leftovers - the image card above / below the image in a BOUNDED frame with the editor header in view, the comment / revision
/// marker washes in light and dark (one pixel on the white page in both), the page layout miniature with its grey text lines, the phase 2 panel remnants (dark native controls, chevron
/// sections, the version panel, whole tab labels) and the card clear of the inspector sheet on a tablet. Gated by <c>TM_WRITE_BASELINES</c>; the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-33/</c>. The behaviour is asserted in <see cref="DocumentEditorRedesignPhase33E2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase33CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string ContractDocumentId = "contract-demo";
    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-33");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The image card BELOW the image (no inspector) and the one-row card ABOVE it (Image inspector open) in a bounded frame: the editor header stays in view in both shots")]
    public async Task CaptureImageCardAboveAndBelow_InABoundedFrame()
    {
        foreach (var (position, closeInspector) in new[] { ("below", true), ("above", false) })
        {
            foreach (var (dark, theme) in Themes)
            {
                var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport&pageFit=off", 1920, 1000, false, dark);
                // the bounded frame scrolls its own document region, the page does not: the header and the ribbon stay put
                var center = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                    arg => {
                        const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]');
                        const image = document.querySelector('[data-canvas-object][data-object-id]');
                        // "below": the image is scrolled up under the ribbon so the card has no room above; "above": the page is left at the top, where the demo image has about 240 px over it
                        if (arg === 'below') region.scrollTop += image.getBoundingClientRect().top - (region.getBoundingClientRect().top + 60);
                        else region.scrollTop = 0;
                        const r = image.getBoundingClientRect();
                        return { x: r.left + r.width / 2, y: r.top + Math.min(r.height, 240) / 4 };
                    }
                    """, position);
                await page.WaitForTimeoutAsync(500);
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
                var header = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                    () => {
                        const h = (document.querySelector('.tm-document-editor__header') ?? document.querySelector('.tm-document-editor__ribbon')).getBoundingClientRect();
                        const card = document.querySelector('[data-testid="document-mini-toolbar"][data-mini-toolbar-mode="object"]');
                        return { top: h.top, bottom: h.bottom, scrollY: window.scrollY, placement: card?.getAttribute('data-placement') ?? '' };
                    }
                    """);
                Assert.IsTrue(header.GetProperty("top").GetDouble() >= -0.5 && header.GetProperty("bottom").GetDouble() > 0, $"{position}/{theme}: the editor header is in view in the bounded frame: {header}");
                if (position == "above" && !string.IsNullOrEmpty(header.GetProperty("placement").GetString()))
                {
                    Assert.AreEqual("above", header.GetProperty("placement").GetString(), $"{theme}: with room above, the one-row card of the open inspector goes ABOVE the image");
                }

                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-card-{position}-bounded-1920-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The comment and revision marker washes on the white page: the same pixels in light and in dark")]
    public async Task CaptureMarkerWashes()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1440, 900, false, dark);
            await page.EvaluateAsync("""
                () => {
                    const marker = document.querySelector('[data-testid="document-canvas-revision-marker"]');
                    const r = marker.getBoundingClientRect();
                    window.scrollBy(0, r.top - window.innerHeight / 2);
                }
                """);
            await page.WaitForTimeoutAsync(700);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"marker-wash-1440-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The page layout miniature: grey text lines between the margins, one column and two columns, light and dark")]
    public async Task CapturePageLayoutPreview()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", 1440, 900, false, dark);
            await ClickRibbonAsync(page, "document-ribbon-tab-layout");
            await ClickRibbonAsync(page, "document-page-layout");
            var panel = page.GetByTestId("document-page-layout-inspector");
            await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(500);
            Assert.IsTrue(await page.Locator("[data-testid='document-page-layout-preview'] .tm-document-page-layout__preview-line").CountAsync() >= 8, "the miniature draws text lines");
            await panel.ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"page-layout-preview-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The phase 2 panel remnants: table and cell panels in dark (native controls), the image inspector's chevron sections, the docked version panel and the inspector's tab row")]
    public async Task CapturePanelRemnants()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false, dark: true);
        var cell = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-table-cell][data-cell-id='contract-pricing-table-r1-item']");
        await page.Mouse.ClickAsync((float)cell.X, (float)cell.Y);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-selection-cell-id') === 'contract-pricing-table-r1-item'", 10_000);
        foreach (var (command, panel, name) in new[] { ("tableProperties", "document-table-properties-panel", "table-panel"), ("cellProperties", "document-cell-properties-panel", "cell-panel") })
        {
            await DocumentEditorRedesignPhase2CaptureE2ETests.RunPaletteCommandAsync(page, command);
            await Assertions.Expect(page.GetByTestId(panel)).ToBeVisibleAsync(new() { Timeout = 10_000 });
            // the panel is scrolled to ITS OWN content (the side panel also holds the tabs and the other panels above it)
            await page.GetByTestId(panel).ScrollIntoViewIfNeededAsync();
            await page.WaitForTimeoutAsync(300);
            await page.GetByTestId("document-side-panel").ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"{name}-dark-1440.png"), Type = ScreenshotType.Png });
        }

        await page.Context.CloseAsync();

        page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false, dark: false);
        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id='contract-inline-image']");
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(400);
        await page.GetByTestId("document-side-panel").ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, "image-inspector-chevrons-light-1440.png"), Type = ScreenshotType.Png });
        await page.Context.CloseAsync();

        foreach (var (dark, theme) in Themes)
        {
            page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await OpenInspectorTabAsync(page, "versions");
            await Assertions.Expect(page.GetByTestId("document-version-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await page.WaitForTimeoutAsync(400);
            await page.GetByTestId("document-side-panel").ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"version-panel-docked-1600-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The image card clear of the inspector sheet on a tablet (820): the Image inspector open as a sheet, the card beside it; and the text selection there, whose toolbar is hidden with the no-room reason")]
    public async Task CaptureImageCardAndTextToolbarBesideTheInspectorSheet()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 820, 1180, true, dark);
            var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id]");
            await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
            try
            {
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 6_000);
            }
            catch (TimeoutException)
            {
                // a tablet keeps the inspector a closed sheet: open its Properties tab by hand - with the image selected it shows the Image inspector
                await OpenInspectorTabAsync(page, "properties");
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 10_000);
            }

            Assert.AreEqual("image", await page.GetByTestId("document-side-panel").GetAttributeAsync("data-context"), $"{theme}: the Image inspector is the open sheet");
            await page.WaitForTimeoutAsync(1000);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"image-card-inspector-sheet-820-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();

            // the text selection beside the sheet: no room for the 360 px toolbar, so it is hidden and the engine says so
            page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId=phase-22-canvas-performance&showToolbar=true&preferLocalDraft=false&height=viewport&pageFit=off", 820, 1180, true, dark);
            await OpenInspectorTabAsync(page, "comments");
            await page.WaitForTimeoutAsync(700);
            var point = await page.EvaluateAsync<int[]?>("""
                () => {
                    const sheet = [...document.querySelectorAll('[data-testid="document-side-panel"]')].find(el => el.checkVisibility && el.checkVisibility() && el.getBoundingClientRect().width > 0);
                    const s = sheet ? sheet.getBoundingClientRect() : null;
                    const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]').getBoundingClientRect();
                    const node = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => { const r = n.getBoundingClientRect(); return r.width > 60 && r.top > region.top + 40 && r.bottom < region.bottom - 40 && (!s || r.left + 40 < s.left); });
                    if (!node) return null;
                    const r = node.getBoundingClientRect();
                    return [Math.round(r.left + 14), Math.round(r.top + r.height / 2)];
                }
                """);
            Assert.IsNotNull(point, $"{theme}: a word outside the sheet was found");
            await page.Mouse.DblClickAsync(point[0], point[1]);
            await page.WaitForTimeoutAsync(900);
            Assert.AreEqual("canvas-selection-no-room", await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-mini-toolbar-reason"), $"{theme}: the toolbar is hidden for lack of room");
            Assert.AreEqual(0, await page.Locator("[data-testid='document-mini-toolbar']:visible").CountAsync(), $"{theme}: no toolbar over the sheet");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"text-toolbar-no-room-sheet-820-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A revision that wraps onto a second line: one marker per line, light and dark, the page margins narrowed")]
    public async Task CaptureWrappedRevisionMarkers()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false, dark);
            await ClickRibbonAsync(page, "document-ribbon-tab-layout");
            await ClickRibbonAsync(page, "document-page-layout");
            await Assertions.Expect(page.GetByTestId("document-page-layout-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            await DocumentEditorRedesignPhase33E2ETests.NarrowTheTextColumnAsync(page);
            var segments = await page.EvaluateAsync<string>("() => JSON.stringify([...document.querySelectorAll('[data-testid=\"document-canvas-revision-marker\"]')].map(m => m.getAttribute('data-revision-id') + '#' + m.getAttribute('data-revision-segment')))");
            StringAssert.Contains(segments, "#1", $"{theme}: a second segment exists: {segments}");
            await page.EvaluateAsync("""
                () => {
                    const marker = document.querySelector('[data-testid="document-canvas-revision-marker"]');
                    window.scrollBy(0, marker.getBoundingClientRect().top - window.innerHeight / 3);
                }
                """);
            await page.WaitForTimeoutAsync(600);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"revision-wrapped-1600-{theme}.png"), Type = ScreenshotType.Png, FullPage = false });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The inspector's text tabs in a right-to-left row: the fade sits on the right edge at the start, the cue flags follow the negative scrollLeft")]
    public async Task CaptureRtlTabFade()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", 820, 1180, true, dark);
            await OpenInspectorTabAsync(page, "comments");
            await page.WaitForTimeoutAsync(600);
            var state = await page.EvaluateAsync<string>("""
                async () => {
                    const panel = document.querySelector('[data-testid="document-side-panel"]');
                    const list = panel.querySelector('[role="tablist"]');
                    panel.setAttribute('dir', 'rtl');
                    // the direction is read once per render of the tab bar: another tab makes Blazor render it (and the module syncs it)
                    [...list.querySelectorAll('[role="tab"]')].find(t => t.getAttribute('aria-selected') !== 'true').click();
                    await new Promise(r => setTimeout(r, 600));
                    list.scrollLeft = 0;
                    list.dispatchEvent(new Event('scroll'));
                    await new Promise(r => setTimeout(r, 200));
                    const atStart = { dir: list.getAttribute('data-tabs-dir'), start: list.getAttribute('data-overflow-start'), end: list.getAttribute('data-overflow-end'), mask: getComputedStyle(list).maskImage };
                    list.scrollLeft = -40;
                    list.dispatchEvent(new Event('scroll'));
                    await new Promise(r => setTimeout(r, 200));
                    return JSON.stringify({ atStart, scrolled: { start: list.getAttribute('data-overflow-start'), end: list.getAttribute('data-overflow-end'), scrollLeft: list.scrollLeft } });
                }
                """);
            using var doc = System.Text.Json.JsonDocument.Parse(state);
            var atStart = doc.RootElement.GetProperty("atStart");
            Assert.AreEqual("rtl", atStart.GetProperty("dir").GetString(), $"{theme}: the row publishes its direction");
            Assert.AreEqual("false", atStart.GetProperty("start").GetString(), $"{theme}: at rest an RTL row is at its start");
            if (atStart.GetProperty("end").GetString() == "true")
            {
                StringAssert.Contains(atStart.GetProperty("mask").GetString(), "to left", $"{theme}: the fade is mirrored to the left edge");
            }

            var scrolled = doc.RootElement.GetProperty("scrolled");
            if (scrolled.GetProperty("scrollLeft").GetDouble() < 0)
            {
                Assert.AreEqual("true", scrolled.GetProperty("start").GetString(), $"{theme}: a negative scrollLeft means the row has moved from its start");
            }

            await page.GetByTestId("document-side-panel").ScreenshotAsync(new LocatorScreenshotOptions { Path = Path.Combine(OutputDirectory, $"inspector-tabs-rtl-820-{theme}.png"), Type = ScreenshotType.Png });
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The comment / revision marker washes under Windows forced colours (emulated): lines in Highlight, no fill over the text")]
    public async Task CaptureMarkerWashesInForcedColors()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1440, 900, false, dark: false);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        await page.EvaluateAsync("""
            () => {
                const marker = document.querySelector('[data-testid="document-canvas-revision-marker"]');
                const r = marker.getBoundingClientRect();
                window.scrollBy(0, r.top - window.innerHeight / 2);
            }
            """);
        await page.WaitForTimeoutAsync(700);
        var paint = await page.EvaluateAsync<string>("() => JSON.stringify([...document.querySelectorAll('[data-testid=\"document-canvas-revision-marker\"]')].map(m => getComputedStyle(m).backgroundColor))");
        StringAssert.Contains(paint, "rgba(0, 0, 0, 0)", $"the forced-colours marker has no fill over the text: {paint}");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, "marker-wash-forced-colors-1440.png"), Type = ScreenshotType.Png, FullPage = false });
        await page.Context.CloseAsync();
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
        if (dark)
        {
            // the demo shell's own switch (the whole page, the shell included, goes dark the way a user gets it); a programmatic flip is the fallback
            var toggle = page.Locator("[data-testid='theme-toggle']:visible");
            if (await toggle.CountAsync() > 0 && !await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')"))
            {
                await toggle.First.ClickAsync();
                await WaitForPredicateAsync(page, "() => !!document.querySelector('.demo-shell')?.classList.contains('dark')", 10_000);
                await page.WaitForTimeoutAsync(450);
            }
            else
            {
                await ApplyThemeAsync(page, dark: true, indigo: false);
            }
        }

        return page;
    }
}
