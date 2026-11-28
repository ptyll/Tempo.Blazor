using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 15 (canvas palette from tokens): screenshots of the chrome the engine paints - the caret, a text range, a table cell range, the
/// table-resize preview, an image selected with its handles and the spelling squiggle - light AND dark (the demo's own theme switch), plus the forced-colors
/// selection, at 1440 px. ELEMENT shots of <c>.tm-document-editor</c>. Gated by <c>TM_WRITE_BASELINES</c> (the one opt-in every screenshot generator of the repo
/// shares through <see cref="BaselineGeneratorTestBase"/>); the PNGs land in <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-15/</c>.
/// The behaviour is asserted in <see cref="DocumentEditorCanvasChromeCssE2ETests"/> (group G).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase15CaptureE2ETests : BaselineGeneratorTestBase
{
    private const string TableDocumentId = "phase-14-canvas-tables";
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string ProofingDocumentId = "phase-7-proofing-czech";

    private static readonly (bool Dark, string Name)[] Themes = [(false, "light"), (true, "dark")];

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-15");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The caret and a selected word on a page of body text, light and dark")]
    public async Task CaptureCaretAndTextSelection()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            await FreezeCaretAsync(page);
            var point = await TextPointAsync(page);
            await page.Mouse.ClickAsync(point[0], point[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);
            await ElementShot(page, $"caret-{theme}.png");
            await page.Mouse.DblClickAsync(point[0], point[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-selection-rect=\"true\"]').length >= 1", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"selection-range-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A table cell range and the column resize preview, light and dark")]
    public async Task CaptureTableChrome()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenHostAsync(TableDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await SetDemoDarkAsync(page, dark);
            var first = await CellRectAsync(page, "canvas-table-phase14-c-layout");
            var second = await CellRectAsync(page, "canvas-table-phase14-c-undo");
            await page.Mouse.MoveAsync(first[0] + first[2] / 2, first[1] + first[3] / 2);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(second[0] + second[2] / 2, second[1] + second[3] / 2, new MouseMoveOptions { Steps = 6 });
            await page.Mouse.UpAsync();
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-table-cell-selection=\"true\"]').length >= 4", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"table-cell-range-{theme}.png");
            await page.Mouse.MoveAsync(first[0] + first[2], first[1] + first[3] / 2);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(first[0] + first[2] + 36, first[1] + first[3] / 2, new MouseMoveOptions { Steps = 5 });
            await page.WaitForTimeoutAsync(250);
            await ElementShot(page, $"table-resize-preview-{theme}.png");
            await page.Mouse.UpAsync();
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("An image selected with its frame and handles, light and dark")]
    public async Task CaptureObjectSelection()
    {
        foreach (var (dark, theme) in Themes)
        {
            var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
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
            await ElementShot(page, $"object-selection-{theme}.png");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The spelling squiggle of the Czech proofing document, light and dark")]
    public async Task CaptureSquiggle()
    {
        foreach (var (dark, theme) in Themes)
        {
            var context = await CreateContextAsync(ContextOptions(1440, 1000, false));
            var page = await context.NewPageAsync();
            await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={ProofingDocumentId}&showToolbar=true&proofing=languagetool&preferLocalDraft=false&disableCollaboration=true&resetSeed=true&height=viewport&pageFit=off", WaitUntilState.DOMContentLoaded);
            await WaitForPredicateAsync(page, "() => Number(document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-proofing-squiggle-count') || '0') >= 1", 45_000);
            await SetDemoDarkAsync(page, dark);
            await page.WaitForTimeoutAsync(600);
            await ElementShot(page, $"squiggle-{theme}.png");
            await context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("Forced colors (emulated), light and DARK scheme: the selection wash paints Highlight, the caret and the handles stay visible on the white paper")]
    public async Task CaptureForcedColorsSelection()
    {
        foreach (var (scheme, name) in new[] { (ColorScheme.Light, "light"), (ColorScheme.Dark, "dark") })
        {
            var page = await OpenHostAsync(ImageDocumentId, "height=viewport&pageFit=off", 1440, 900);
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active, ColorScheme = scheme });
            await FreezeCaretAsync(page);
            var point = await TextPointAsync(page);
            await page.Mouse.ClickAsync(point[0], point[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-caret=\"true\"]').length === 1", 10_000);
            await page.WaitForTimeoutAsync(200);
            await ElementShot(page, $"caret-forced-colors-{name}.png");
            await page.Mouse.DblClickAsync(point[0], point[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-selection-rect=\"true\"]').length >= 1", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"selection-forced-colors-{name}.png");
            var image = await page.EvaluateAsync<int[]>("""
                () => {
                    const r = document.querySelector('[data-canvas-object][data-object-id="canvas-image-phase15-main"]').getBoundingClientRect();
                    return [Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)];
                }
                """);
            await page.Mouse.ClickAsync(image[0], image[1]);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-canvas-object-resize-handle]').length === 8", 10_000);
            await page.WaitForTimeoutAsync(300);
            await ElementShot(page, $"object-selection-forced-colors-{name}.png");
            await page.Context.CloseAsync();
        }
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

    // The caret blinks with a step-end animation: a still frame of it is the point of the shot.
    private static Task FreezeCaretAsync(IPage page)
        => page.EvaluateAsync("() => { const s = document.createElement('style'); s.textContent = '.tm-document-canvas-caret{animation:none}'; document.head.appendChild(s); }");

    private static Task<int[]> TextPointAsync(IPage page)
        => page.EvaluateAsync<int[]>("""
            () => {
                const node = Array.from(document.querySelectorAll('[data-canvas-text-rect]'))
                    .filter(n => { const r = n.getBoundingClientRect(); return r.width > 60 && r.top > 120 && r.bottom < innerHeight - 40; })
                    .sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0];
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

    private static Task ElementShot(IPage page, string fileName)
        => page.Locator(".tm-document-editor").First.ScreenshotAsync(new LocatorScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, fileName),
            Type = ScreenshotType.Png,
        });
}
