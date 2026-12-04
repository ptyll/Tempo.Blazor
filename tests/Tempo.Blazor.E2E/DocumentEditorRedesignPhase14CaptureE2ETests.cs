using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 14 (canvas chrome CSS): before / after screenshots of the 44 formerly dead <c>::deep(.x)</c> rules of the canvas host, one
/// group per method (A ruler, B block visualisation + non-printing marks, C engine root and modes, D caret / selection / object chrome, E presence,
/// F forced colors), light AND dark (the demo's own theme switch), at 1440 px. The shots are ELEMENT shots of <c>.tm-document-editor</c> except where the
/// point is the page (the ruler of the flowing editor sticks to the WINDOW). Gated by <c>TM_WRITE_BASELINES</c> (the one opt-in every screenshot generator of the repo shares through <see cref="BaselineGeneratorTestBase"/>; the plan text calls it TM_SCREENSHOT_PHASE); the PNGs land in
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-14/</c> prefixed with the stage (<c>TM_PHASE14_STAGE</c> = before | after, default
/// after). The behaviour is asserted in <see cref="DocumentEditorCanvasChromeCssE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase14CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string TableDocumentId = "phase-14-canvas-tables";
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string CollaborationBlockId = "canvas-typing-body";

    // The shots of the content groups (blocks, caret, selection, presence) are taller than the review screen so the document body is in them, not only the chrome above it.
    private const int TallViewport = 1300;

    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string Stage
    {
        get
        {
            var stage = Environment.GetEnvironmentVariable("TM_PHASE14_STAGE");
            return string.IsNullOrWhiteSpace(stage) ? "after" : stage.Trim();
        }
    }

    private static string OutputDirectory
    {
        get
        {
            var target = Environment.GetEnvironmentVariable("TM_DOCUMENT_EDITOR_BASELINE_DIR");
            var name = string.IsNullOrWhiteSpace(target) ? "phase-14" : target.Trim();
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", name);
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("A - the ruler: the flowing editor (fitted page; the ruler scales with it and sticks to the WINDOW), the bounded frame (sticks to the doc region) and an unfitted page")]
    public async Task CaptureGroupA_Ruler()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenDemoAsync(1440, 900, bounded: false);
            await SetDemoDarkAsync(page, dark);
            await ElementShot(page, $"A-ruler-flowing-top-{theme}.png");
            // The demo layout scrolls its content area, a bare page the window: the real scroller of the flowing editor is found, not assumed.
            await page.EvaluateAsync("""
                () => {
                    let node = document.querySelector('.tm-document-editor').parentElement;
                    while (node && node !== document.body) {
                        const overflowY = getComputedStyle(node).overflowY;
                        if ((overflowY === 'auto' || overflowY === 'scroll') && node.scrollHeight > node.clientHeight + 1) break;
                        node = node.parentElement;
                    }
                    (node && node !== document.body ? node : document.scrollingElement).scrollTop = 1100;
                }
                """);
            await page.WaitForTimeoutAsync(400);
            await PageShot(page, $"A-ruler-flowing-scrolled-{theme}.png");
            await page.Context.CloseAsync();

            page = await OpenDemoAsync(1440, 900, bounded: true);
            await SetDemoDarkAsync(page, dark);
            await ElementShot(page, $"A-ruler-bounded-top-{theme}.png");
            await page.EvaluateAsync("() => { document.querySelector('[data-region=\"doc\"][data-scroll-viewport=\"true\"]').scrollTop = 520; }");
            await page.WaitForTimeoutAsync(400);
            await ElementShot(page, $"A-ruler-bounded-scrolled-{theme}.png");
            await page.Context.CloseAsync();

            page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            await ElementShot(page, $"A-ruler-unfitted-{theme}.png");
            await page.Context.CloseAsync();

            // A page wider than the column: the host scrolls sideways and the ruler keeps to the page edge (flowing editor), light and dark.
            page = await OpenHostAsync(ImageDocumentId, "pageFit=off", 900, 900);
            await SetDemoDarkAsync(page, dark);
            await page.EvaluateAsync("() => { document.querySelector('[data-testid=\"document-canvas-engine-host\"]').scrollLeft = 200; }");
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page, $"A-ruler-flowing-unfitted-scrolled-sideways-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("B - View > Show blocks and Non-printing characters: dashed block boundaries and the pilcrow marks")]
    public async Task CaptureGroupB_BlocksAndNonPrinting()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenDemoAsync(1440, TallViewport, bounded: true);
            await SetDemoDarkAsync(page, dark);
            await ClickRibbonAsync(page, "document-ribbon-tab-view");
            await ClickRibbonAsync(page, "document-show-blocks");
            await ClickRibbonAsync(page, "document-toggle-nonprinting");
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-show-blocks-overlay\"]') && document.querySelector('[data-testid=\"document-canvas-nonprinting-overlay\"]')", 15_000);
            await page.WaitForTimeoutAsync(400);
            await ElementShot(page, $"B-blocks-nonprinting-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("C - the engine root and its modes: the reading mode and the print preview, bounded frame")]
    public async Task CaptureGroupC_ReadingAndPrintPreview()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenDemoAsync(1440, 900, bounded: true);
            await SetDemoDarkAsync(page, dark);
            await ElementShot(page, $"C-engine-print-{theme}.png");
            await page.EvaluateAsync("""
                async () => {
                    const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                    const module = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                    module.execCommand(host.getAttribute('data-canvas-engine-handle'), 'readingMode', '{}');
                }
                """);
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-view-mode') === 'reading'", 15_000);
            await page.WaitForTimeoutAsync(500);
            await ElementShot(page, $"C-engine-reading-{theme}.png");
            await page.Context.CloseAsync();

            page = await OpenDemoAsync(1440, 900, bounded: true);
            await SetDemoDarkAsync(page, dark);
            await page.GetByTestId("document-header-print-preview").ClickAsync();
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-print-preview-active') === 'true' && document.querySelector('[data-testid=\"document-print-preview-pages\"]')", 20_000);
            await page.WaitForTimeoutAsync(600);
            await ElementShot(page, $"C-engine-print-preview-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("D - the caret, a text range, a table cell range, the table-resize preview and an image selected with its handles")]
    public async Task CaptureGroupD_SelectionChrome()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenDemoAsync(1440, TallViewport, bounded: true);
            await SetDemoDarkAsync(page, dark);
            await FreezeCaretAsync(page);
            var point = await TextPointAsync(page);
            await page.Mouse.ClickAsync(point[0], point[1]);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"D-caret-{theme}.png");
            await page.Mouse.DblClickAsync(point[0], point[1]);
            await page.WaitForTimeoutAsync(400);
            await ElementShot(page, $"D-selection-range-{theme}.png");
            await page.Context.CloseAsync();

            page = await OpenHostAsync(TableDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            var first = await CellRectAsync(page, "canvas-table-phase14-c-layout");
            var second = await CellRectAsync(page, "canvas-table-phase14-c-undo");
            await page.Mouse.MoveAsync(first[0] + first[2] / 2, first[1] + first[3] / 2);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(second[0] + second[2] / 2, second[1] + second[3] / 2, new MouseMoveOptions { Steps = 6 });
            await page.Mouse.UpAsync();
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-table-cell-selection=\"true\"]').length >= 4", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"D-table-cell-range-{theme}.png");
            await page.Mouse.MoveAsync(first[0] + first[2], first[1] + first[3] / 2);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(first[0] + first[2] + 36, first[1] + first[3] / 2, new MouseMoveOptions { Steps = 5 });
            await page.WaitForTimeoutAsync(250);
            await ElementShot(page, $"D-table-resize-preview-{theme}.png");
            await page.Mouse.UpAsync();
            await page.Context.CloseAsync();

            page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            var image = await page.EvaluateAsync<int[]>("""
                () => {
                    const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                    return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
                }
                """);
            await page.Mouse.ClickAsync(image[0], image[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"D-object-selection-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("E - the presence of a remote collaborator: the caret and its name label")]
    public async Task CaptureGroupE_Presence()
    {
        foreach (var (dark, theme) in Themes)
        {
            var documentId = $"phase-20-canvas-collaboration-offline-{Guid.NewGuid():N}";
            var contextA = await CreateContextAsync(ContextOptions(1440, TallViewport, false));
            var contextB = await CreateContextAsync(ContextOptions(1440, TallViewport, false));
            var pageA = await OpenCollaborationAsync(contextA, documentId);
            var pageB = await OpenCollaborationAsync(contextB, documentId);
            await SetDemoDarkAsync(pageB, dark);
            var point = await pageA.EvaluateAsync<int[]>("""
                blockId => {
                    const rects = Array.from(document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${blockId}"]`));
                    const r = rects[rects.length - 1].getBoundingClientRect();
                    return [Math.round(r.right - 1), Math.round(r.top + r.height / 2)];
                }
                """, CollaborationBlockId);
            await pageA.Mouse.ClickAsync(point[0], point[1]);
            await pageA.Keyboard.PressAsync("End");
            await pageA.Keyboard.TypeAsync("-A", new KeyboardTypeOptions { Delay = 20 });
            await pageA.Keyboard.PressAsync("ArrowLeft");
            await WaitForPredicateAsync(pageB, "() => { const c = document.querySelector('[data-testid=\"document-canvas-remote-caret\"]'); return c && c.getBoundingClientRect().height > 8 && c.querySelector('.tm-document-canvas-presence__label')?.textContent?.trim(); }", 20_000);
            await pageB.WaitForTimeoutAsync(300);
            await ElementShot(pageB, $"E-presence-{theme}.png");
            await contextA.CloseAsync();
            await contextB.CloseAsync();
        }
    }

    [TestMethod]
    [Description("F - forced colors (emulated): the ruler, the selection and the object handles paint with system colors")]
    public async Task CaptureGroupF_ForcedColors()
    {
        var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        await page.WaitForTimeoutAsync(500);
        await ElementShot(page, "F-forced-colors-ruler.png");
        var image = await page.EvaluateAsync<int[]>("""
            () => {
                const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
            }
            """);
        await page.Mouse.ClickAsync(image[0], image[1]);
        await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
        await page.WaitForTimeoutAsync(300);
        await ElementShot(page, "F-forced-colors-object-selection.png");
        await page.Context.CloseAsync();
    }

    private async Task<IPage> OpenDemoAsync(int width, int height, bool bounded)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        var url = bounded ? BoundedDocumentEditorUrl(BaseUrl, "documentId=contract-demo") : FlowingDocumentEditorUrl(BaseUrl, "documentId=contract-demo");
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(900);
        return page;
    }

    private async Task<IPage> OpenHostAsync(string documentId, string query, int width, int height)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={documentId}&showToolbar=true&preferLocalDraft=false&{query}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(900);
        return page;
    }

    private async Task<IPage> OpenCollaborationAsync(IBrowserContext context, string documentId)
    {
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={Uri.EscapeDataString(documentId)}&showToolbar=true&autosaveMs=30000");
        await WaitForPredicateAsync(page, $"() => document.querySelector('[data-testid=\"document-canvas-engine-host\"][data-canvas-engine-ready=\"true\"]') && document.querySelectorAll('[data-canvas-text-rect][data-block-id=\"{CollaborationBlockId}\"]').length >= 1", 45_000);
        return page;
    }

    // The caret blinks with a step-end animation: a still frame of it is the point of the shot.
    private static Task FreezeCaretAsync(IPage page)
        => page.EvaluateAsync("() => { const s = document.createElement('style'); s.textContent = '.tm-document-canvas-caret{animation:none!important}'; document.head.appendChild(s); }");

    private static Task<int[]> TextPointAsync(IPage page)
        => page.EvaluateAsync<int[]>("""
            () => {
                const region = (document.querySelector('[data-region="doc"][data-scroll-viewport="true"]') || document.body).getBoundingClientRect();
                const node = Array.from(document.querySelectorAll('[data-canvas-text-rect]'))
                    .find(n => { const r = n.getBoundingClientRect(); return r.width > 60 && r.top > region.top + 60 && r.bottom < region.bottom - 60; });
                const r = node.getBoundingClientRect();
                return [Math.round(r.left + 12), Math.round(r.top + r.height / 2)];
            }
            """);

    private static async Task<float[]> CellRectAsync(IPage page, string cellId)
    {
        var rect = await page.EvaluateAsync<double[]>(
            """
            cellId => {
                const r = document.querySelector(`[data-canvas-table-cell][data-cell-id="${cellId}"]`).getBoundingClientRect();
                return [r.left, r.top, r.width, r.height];
            }
            """,
            cellId);
        return rect.Select(value => (float)value).ToArray();
    }

    // The demo's own theme switch (ThemeService): the shell carries `dark` and the page background follows, which a hand-set data-theme does not do.
    private static async Task SetDemoDarkAsync(IPage page, bool dark)
    {
        var isDark = await page.EvaluateAsync<bool>("() => !!document.querySelector('.demo-shell')?.classList.contains('dark')");
        if (isDark != dark)
        {
            await page.Locator("[data-testid='theme-toggle']:visible").First.ClickAsync();
        }

        await WaitForPredicateAsync(page, $"() => !!document.querySelector('.demo-shell')?.classList.contains('dark') === {(dark ? "true" : "false")}", 10_000);
        await page.WaitForTimeoutAsync(450); // the shell's colour transition
    }

    private static Task PageShot(IPage page, string fileName)
        => page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory, $"{Stage}-{fileName}"), Type = ScreenshotType.Png });

    private static Task ElementShot(IPage page, string fileName)
        => page.Locator(".tm-document-editor").First.ScreenshotAsync(new LocatorScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, $"{Stage}-{fileName}"),
            Type = ScreenshotType.Png,
        });
}
