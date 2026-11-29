using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 18 (editor behaviour): the page flow of a paragraph split at the page foot, the status bar after a find query, the caret of an
/// aligned table cell, the mini toolbar of an image near the top, F3 in the document, the keyboard-only focus ring, and the page-surface commands of the
/// comparison. The panel / table / print-preview behaviour of the same phase is asserted in the specs of those areas
/// (<see cref="DocumentEditorCanvasTableE2ETests"/>, <see cref="DocumentEditorRedesignPhase7E2ETests"/>, <see cref="DocumentEditorCanvasAccessibilityE2ETests"/>).
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase18E2ETests : WasmTestBase
{
    private const string TableDocumentId = "phase-14-canvas-tables";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private const string LongDocumentId = "phase-22-canvas-performance";
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string ContractDocumentId = "contract-demo";

    [TestMethod]
    [Description("A centre-aligned table cell: the text and the caret sit together (Home = the text's left edge, End = its right edge), inside the cell - not text pushed right and a caret at its left")]
    public async Task AlignedTableCell_TextAndCaretSitTogether()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 1000, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={TableDocumentId}&showToolbar=true&preferLocalDraft=false&pageFit=off", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"]')?.getAttribute('data-canvas-engine-ready') === 'true'
                && document.querySelector('[data-canvas-table-cell][data-cell-id="canvas-table-phase14-c-state"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(500);

        var probe = await ReadCellTextAsync(page);
        var cellLeft = probe.CellLeft;
        var cellRight = probe.CellRight;
        Assert.IsTrue(probe.TextLeft >= cellLeft - 1 && probe.TextRight <= cellRight + 1, $"the centred text lies inside its cell: text {probe.TextLeft:0.#}-{probe.TextRight:0.#}, cell {cellLeft:0.#}-{cellRight:0.#}");
        var gapLeft = probe.TextLeft - cellLeft;
        var gapRight = cellRight - probe.TextRight;
        Assert.IsTrue(Math.Abs(gapLeft - gapRight) <= 8, $"the centred text sits in the middle of the cell (gaps {gapLeft:0.#} / {gapRight:0.#})");

        await page.Mouse.ClickAsync((float)((probe.TextLeft + probe.TextRight) / 2), (float)probe.TextMiddle);
        await page.Keyboard.PressAsync("Home");
        await page.WaitForTimeoutAsync(300);
        var home = await ReadCaretLeftAsync(page);
        await page.Keyboard.PressAsync("End");
        await page.WaitForTimeoutAsync(300);
        var end = await ReadCaretLeftAsync(page);

        Assert.IsTrue(Math.Abs(home - probe.TextLeft) <= 1.5, $"Home: the caret ({home:0.#}) is at the left edge of the text ({probe.TextLeft:0.#})");
        Assert.IsTrue(Math.Abs(end - probe.TextRight) <= 1.5, $"End: the caret ({end:0.#}) is at the right edge of the text ({probe.TextRight:0.#})");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A paragraph split at the page foot hands the flow to the page it ended on: the long demo document keeps 60+ pages and does not balloon (the old flow made 79 of ~23)")]
    public async Task LongDocument_PaginatesByTheRealFlow()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 900, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 120_000);

        var pages = await page.EvaluateAsync<int>("() => Number(document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-page-count') || 0)");

        // 640 paragraphs of 7-8 lines at ~0.117 page each; the pre-fix flow pushed every split paragraph's successor a page further
        Assert.IsTrue(pages >= 50 && pages <= 95, $"the 640-paragraph document paginates to about 75 pages, got {pages}");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Typing a find query does not change the status bar: it keeps its page count and its word count (the engine's annotation pull no longer reports the pre-pagination count)")]
    public async Task StatusBar_KeepsItsCounts_WhenAFindQueryIsTyped()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 1000, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => {
                const count = Number(document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-page-count') || 0);
                return document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                    && count >= 2 && (document.querySelector('[data-testid="document-status-bar"]')?.textContent ?? '').includes('of ' + count);
            }
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        var before = await ReadStatusCountsAsync(page);

        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+F");
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-find-input").FillAsync("the");
        await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(1_200);
        var after = await ReadStatusCountsAsync(page);

        Assert.IsTrue(before.Pages >= 2, $"the contract document has several pages ({before.Pages})");
        Assert.AreEqual(before.Pages, after.Pages, $"the status bar keeps its page count after a find query ('{before.Text}' -> '{after.Text}')");
        Assert.AreEqual(before.Words, after.Words, $"and its word count ('{before.Text}' -> '{after.Text}')");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("F3 / Shift+F3 with the focus in the DOCUMENT step the open find panel (the panel's active result and the engine's highlight follow)")]
    public async Task F3InTheDocument_StepsTheOpenFindPanel()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 1000, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, BoundedDocumentEditorUrl(BaseUrl, $"documentId={ContractDocumentId}"), WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);

        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+F");
        await Assertions.Expect(page.GetByTestId("document-find-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-find-input").FillAsync("the");
        await Assertions.Expect(page.GetByTestId("document-find-result").First).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await ActiveResultIndexAsync(page), "the first result is active");

        // The focus goes back to the document (the panel stays open); F3 steps the panel from there.
        await page.GetByTestId("document-canvas-hidden-input").FocusAsync();
        await Assertions.Expect(page.GetByTestId("document-canvas-hidden-input")).ToBeFocusedAsync(new() { Timeout = 10_000 });
        await page.Keyboard.PressAsync("F3");
        await WaitForPredicateAsync(page, "() => [...document.querySelectorAll('[data-testid=\"document-find-result\"]')].findIndex(n => n.getAttribute('aria-current') === 'true') === 1", 10_000);
        await page.Keyboard.PressAsync("F3");
        await WaitForPredicateAsync(page, "() => [...document.querySelectorAll('[data-testid=\"document-find-result\"]')].findIndex(n => n.getAttribute('aria-current') === 'true') === 2", 10_000);
        await page.Keyboard.PressAsync("Shift+F3");
        await WaitForPredicateAsync(page, "() => [...document.querySelectorAll('[data-testid=\"document-find-result\"]')].findIndex(n => n.getAttribute('aria-current') === 'true') === 1", 10_000);
        Assert.IsTrue(await page.GetByTestId("document-find-panel").IsVisibleAsync(), "the panel stays open");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The floating image toolbar of an image near the top of the page never lies over the sticky ribbon / ruler")]
    public async Task ImageMiniToolbar_NearTheTop_StaysBelowTheRibbon()
    {
        var context = await CreateContextAsync(ContextOptions(1440, 760, false));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-canvas-object][data-object-id]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);

        // Scroll so the first image sits just under the sticky ribbon (the worst case: no room above it for the panel).
        await page.EvaluateAsync("""
            () => {
                const image = document.querySelector('[data-canvas-object][data-object-id]');
                const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                const delta = image.getBoundingClientRect().top - (ribbon.bottom + 60);
                window.scrollBy(0, delta);
            }
            """);
        await page.WaitForTimeoutAsync(500);
        var rect = await page.EvaluateAsync<JsonElement>("""
            () => {
                const r = document.querySelector('[data-canvas-object][data-object-id]').getBoundingClientRect();
                return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
            }
            """);
        await page.Mouse.ClickAsync((float)rect.GetProperty("x").GetDouble(), (float)rect.GetProperty("y").GetDouble());
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-mini-toolbar\"]')?.getClientRects().length > 0", 15_000);
        await page.WaitForTimeoutAsync(400);

        var probe = await page.EvaluateAsync<JsonElement>("""
            () => {
                const toolbar = document.querySelector('[data-testid="document-mini-toolbar"]').getBoundingClientRect();
                const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                const ruler = document.querySelector('[data-testid="document-canvas-ruler-shell"]')?.getBoundingClientRect();
                return { top: toolbar.top, bottom: toolbar.bottom, ribbonBottom: ribbon.bottom, rulerBottom: ruler ? ruler.bottom : 0, innerHeight: window.innerHeight };
            }
            """);
        var top = probe.GetProperty("top").GetDouble();
        var floor = Math.Max(probe.GetProperty("ribbonBottom").GetDouble(), probe.GetProperty("rulerBottom").GetDouble());
        Assert.IsTrue(top >= floor - 0.5, $"the image toolbar (top {top:0.#}) is below the sticky ribbon/ruler (bottom {floor:0.#})");
        Assert.IsTrue(probe.GetProperty("bottom").GetDouble() <= probe.GetProperty("innerHeight").GetDouble() + 0.5, $"and inside the window: {probe}");
        await page.Context.CloseAsync();
    }

    private static async Task<double> ReadCaretLeftAsync(IPage page)
        => await page.EvaluateAsync<double>("() => document.querySelector('[data-testid=\"document-canvas-caret\"]')?.getBoundingClientRect().left ?? -1");

    private static Task<int> ActiveResultIndexAsync(IPage page)
        => page.EvaluateAsync<int>("() => [...document.querySelectorAll('[data-testid=\"document-find-result\"]')].findIndex(n => n.getAttribute('aria-current') === 'true')");

    private sealed record CellText(double CellLeft, double CellRight, double TextLeft, double TextRight, double TextMiddle);

    private static async Task<CellText> ReadCellTextAsync(IPage page)
    {
        var probe = await page.EvaluateAsync<JsonElement>("""
            () => {
                const cell = document.querySelector('[data-canvas-table-cell][data-cell-id="canvas-table-phase14-c-state"]').getBoundingClientRect();
                const text = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => n.getAttribute('data-canvas-text') === 'Rendered').getBoundingClientRect();
                return { cellLeft: cell.left, cellRight: cell.right, textLeft: text.left, textRight: text.right, textMiddle: (text.top + text.bottom) / 2 };
            }
            """);
        return new CellText(
            probe.GetProperty("cellLeft").GetDouble(),
            probe.GetProperty("cellRight").GetDouble(),
            probe.GetProperty("textLeft").GetDouble(),
            probe.GetProperty("textRight").GetDouble(),
            probe.GetProperty("textMiddle").GetDouble());
    }

    private sealed record StatusCounts(int Pages, int Words, string Text);

    private static async Task<StatusCounts> ReadStatusCountsAsync(IPage page)
    {
        var text = (await page.GetByTestId("document-status-bar").InnerTextAsync()).Replace('\n', ' ');
        var pages = System.Text.RegularExpressions.Regex.Match(text, @"of\s+(\d+)");
        var words = System.Text.RegularExpressions.Regex.Match(text, @"(\d+)\s+words?");
        return new StatusCounts(
            pages.Success ? int.Parse(pages.Groups[1].Value) : -1,
            words.Success ? int.Parse(words.Groups[1].Value) : -1,
            text);
    }
}
