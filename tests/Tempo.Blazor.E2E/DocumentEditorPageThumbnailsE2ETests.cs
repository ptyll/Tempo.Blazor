using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 16: the page navigator shows a scaled-down picture of the REAL page instead of a paper placeholder. The thumbnails are
/// JS-owned canvases painted lazily from the engine's display list (<c>view/page-thumbnails.mjs</c>); this class asserts what a reader and a host can
/// observe: real pixels, only the edited page repaints, a bounded number of live canvases on a 60+ page document, the arrow keys and the active page
/// without a stolen focus, the same paper in both themes and the static <c>Placeholder</c> mode.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[TestCategory("DocumentEditor:PageThumbnails")]
[DoNotParallelize]
public sealed class DocumentEditorPageThumbnailsE2ETests : WasmTestBase
{
    private const string LongDocumentId = "phase-22-canvas-performance";
    private const string Thumbnails = "[data-region='nav'] .tm-document-page-navigator__thumbnail";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The thumbnail of page 1 is a canvas with real (non-white) pixels, named 'Page 1 of N', framed by CSS; the card matches the page ratio")]
    public async Task Thumbnail_OfPageOne_IsARealPicture_WithAnAccessibleName()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport");
        await WaitForThumbnailAsync(page, 0, "painted");

        var probe = await ReadThumbnailAsync(page, 0);
        Assert.IsTrue(probe.NonWhitePixels > 50, $"the thumbnail has real content, got {probe.NonWhitePixels} non-white pixels");
        Assert.IsTrue(probe.CanvasWidth > 0 && probe.CanvasWidth <= 320, $"the backing store is capped at 320 px, got {probe.CanvasWidth}");
        Assert.IsTrue(Math.Abs(probe.CanvasWidth / (double)probe.CanvasHeight - probe.CssWidth / probe.CssHeight) < 0.05, "the card has the ratio of the picture it holds");
        Assert.AreEqual("true", probe.SpanAriaHidden, "the picture is decorative: the page button carries the name");
        Assert.AreEqual("1", probe.Revision);

        var total = await page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']").CountAsync();
        var firstItem = page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']").First;
        Assert.AreEqual($"Page 1 of {total}", await firstItem.GetAttributeAsync("aria-label"));
        Assert.AreEqual("page", await firstItem.GetAttributeAsync("aria-current"));

        Assert.IsFalse(string.IsNullOrWhiteSpace(probe.FrameColor), "the card has a (token) frame");
        AssertNoClientErrors(errors, "thumbnail page 1");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Typing on page 1 repaints thumbnail 1 within a second (its pixels change), thumbnail 3 is not repainted")]
    public async Task Typing_OnPageOne_RepaintsOnlyThumbnailOne()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport&pageFit=off");
        await WaitForThumbnailAsync(page, 0, "painted");
        await WaitForThumbnailAsync(page, 2, "painted");
        var before1 = await ReadThumbnailAsync(page, 0);
        var before3 = await ReadThumbnailAsync(page, 2);

        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+Home");
        await page.Keyboard.TypeAsync("XY");

        await page.WaitForFunctionAsync(
            """
            before => {
                const s = document.querySelector("[data-region='nav'] .tm-document-page-navigator__thumbnail[data-page-index='0']");
                return Number(s?.getAttribute('data-thumbnail-revision') || '0') > before;
            }
            """,
            int.Parse(before1.Revision),
            new PageWaitForFunctionOptions { Timeout = 5_000 });
        var after1 = await ReadThumbnailAsync(page, 0);
        var after3 = await ReadThumbnailAsync(page, 2);
        Assert.AreNotEqual(before1.PixelHash, after1.PixelHash, "the picture of page 1 changed");
        Assert.AreEqual(before3.Revision, after3.Revision, "page 3 was not repainted");
        Assert.AreEqual(before3.PixelHash, after3.PixelHash, "page 3 shows the same pixels");
        AssertNoClientErrors(errors, "typing repaint");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Typing 50 characters on page 1 repaints its thumbnail at most 3 times (debounce), not once per key")]
    public async Task Typing_FiftyCharacters_RepaintsTheThumbnailAtMostThreeTimes()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport&pageFit=off");
        await WaitForThumbnailAsync(page, 0, "painted");
        var before = int.Parse((await ReadThumbnailAsync(page, 0)).Revision);

        await page.GetByTestId("document-canvas-engine-host").ClickAsync();
        await page.Keyboard.PressAsync("Control+Home");
        await page.Keyboard.TypeAsync(new string('a', 50), new KeyboardTypeOptions { Delay = 15 });
        await page.WaitForTimeoutAsync(2_500);

        var after = int.Parse((await ReadThumbnailAsync(page, 0)).Revision);
        Assert.IsTrue(after > before, "the page did repaint at least once");
        Assert.IsTrue(after - before <= 3, $"50 keys cost {after - before} repaints of the thumbnail, expected at most 3");
        AssertNoClientErrors(errors, "typing 50");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A 60+ page document: at most 30 live canvases, all small, the last page paints after the list scrolled, the UI never freezes")]
    public async Task LargeDocument_KeepsALiveCanvasBudget_AndNeverFreezesTheUi()
    {
        var context = await CreateContextAsync(ContextOptions(1920, 1080, false));
        var page = await context.NewPageAsync();
        var errors = CollectErrors(page);
        var notFound = new List<string>();
        page.Response += (_, response) =>
        {
            if (response.Status == 404)
            {
                notFound.Add(response.Url);
            }
        };
        // the long seed lives in the client-side demo provider (canvas-engine-host), not in the demo API behind /document-editor
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 120_000);
        await UnfoldNavigationAsync(page);
        await WaitForThumbnailAsync(page, 0, "painted");

        var pageCount = await page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']").CountAsync();
        Assert.IsTrue(pageCount >= 60, $"the long document paginates into many pages, got {pageCount}");
        await InstallFrameGapProbeAsync(page);

        // Scroll whatever scrolls the navigator (its own scroller, or the page when the column is as tall as its list) to the end in steps: the
        // pages leave and enter the window.
        var maxAlive = 0;
        for (var step = 0; step < 14; step++)
        {
            await ScrollNavigatorAsync(page, "step");
            await page.WaitForTimeoutAsync(250);
            maxAlive = Math.Max(maxAlive, await page.Locator($"{Thumbnails} > canvas").CountAsync());
        }

        await ScrollNavigatorAsync(page, "end");
        await WaitForThumbnailAsync(page, pageCount - 1, "painted");
        maxAlive = Math.Max(maxAlive, await page.Locator($"{Thumbnails} > canvas").CountAsync());
        Assert.IsTrue(maxAlive > 0 && maxAlive <= 30, $"live thumbnail canvases are capped at 30, saw {maxAlive}");

        var widths = await page.EvaluateAsync<int[]>($"() => Array.from(document.querySelectorAll(\"{Thumbnails} > canvas\")).map(c => c.width)");
        Assert.IsTrue(widths.All(width => width <= 320), $"no backing store wider than 320 px, got {string.Join(",", widths)}");
        var first = await ReadThumbnailAsync(page, 0);
        Assert.AreEqual("pending", first.State, "the first thumbnail gave its canvas back when it left the window");
        Assert.AreEqual(0, first.CanvasWidth, "no canvas is held outside the window");

        var gap = await page.EvaluateAsync<double>("() => window.__tmFrameGap?.max ?? -1");
        Assert.IsTrue(gap >= 0 && gap < 700, $"the longest gap between two animation frames while the navigator scrolled was {gap} ms");

        // The way back paints page 1 again.
        await ScrollNavigatorAsync(page, "start");
        await WaitForThumbnailAsync(page, 0, "painted");
        // The large demo document has no stored versions / comments: its 404 reads are the demo API's, never an asset of the editor or this module.
        Assert.IsFalse(notFound.Any(url => url.Contains("_content", StringComparison.Ordinal) || url.Contains("thumbnail", StringComparison.OrdinalIgnoreCase)), $"no editor asset is missing: {string.Join(", ", notFound)}");
        AssertNoClientErrors(errors.Where(error => !error.Contains("Failed to load resource", StringComparison.Ordinal)).ToList(), "large document thumbnails");
        TestContext.WriteLine($"404s of the demo page: {string.Join(", ", notFound)}");
        await context.CloseAsync();
    }

    [TestMethod]
    [Description("Placeholder mode: no canvas, no thumbnail state - and the keyboard model is the same: ONE roving tab stop, the arrow keys move between the pages")]
    public async Task PlaceholderMode_PaintsNothing_ButKeepsTheKeyboardModel()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport&pageThumbnails=placeholder");
        var items = page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']");
        await Assertions.Expect(items.First).ToBeVisibleAsync(new() { Timeout = 20_000 });
        await page.WaitForFunctionAsync(
            "() => document.querySelector(\"[data-region='nav'] [data-testid='document-page-navigator-item']\")?.getAttribute('tabindex') !== null",
            null,
            new PageWaitForFunctionOptions { Timeout = 20_000 });
        await page.WaitForTimeoutAsync(1_000);

        Assert.AreEqual(0, await page.Locator($"{Thumbnails} > canvas").CountAsync(), "no canvas is allocated");
        Assert.AreEqual(0, await page.Locator($"{Thumbnails}[data-thumbnail-state]").CountAsync(), "nothing is painted and no state is published");
        var tabindexes = await items.EvaluateAllAsync<string?[]>("els => els.map(e => e.getAttribute('tabindex'))");
        Assert.AreEqual(1, tabindexes.Count(value => value == "0"), "exactly one tab stop");
        Assert.IsTrue(tabindexes.Where(value => value != "0").All(value => value == "-1"));
        Assert.IsTrue((await items.First.GetAttributeAsync("aria-label"))!.StartsWith("Page 1 of", StringComparison.Ordinal));

        await items.Nth(0).FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        var focused = await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')");
        Assert.IsTrue(focused is "1" or "2", $"ArrowDown moved to the next row of the grid (page index {focused})");
        AssertNoClientErrors(errors, "placeholder mode");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Arrow keys / Home / End move between the page buttons, only the active page is a tab stop, and the active page follows the document scroll without stealing the focus")]
    public async Task Keyboard_MovesBetweenPages_AndTheActivePageFollowsTheScrollWithoutStealingFocus()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport");
        await WaitForThumbnailAsync(page, 0, "painted");
        var items = page.Locator("[data-region='nav'] [data-testid='document-page-navigator-item']");

        var tabindexes = await items.EvaluateAllAsync<string?[]>("els => els.map(e => e.getAttribute('tabindex'))");
        Assert.AreEqual("0", tabindexes[0], "the active page is the tab stop");
        Assert.IsTrue(tabindexes.Skip(1).All(value => value == "-1"), "every other page is skipped by Tab");

        await items.Nth(0).FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        Assert.AreEqual("1", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')"));
        await page.Keyboard.PressAsync("ArrowDown");
        var afterDown = await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')");
        Assert.IsTrue(afterDown is "2" or "3", $"ArrowDown steps by the number of columns of the grid (page index {afterDown})");
        await page.Keyboard.PressAsync("Home");
        await page.Keyboard.PressAsync("End");
        var last = (await items.CountAsync() - 1).ToString();
        Assert.AreEqual(last, await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')"));
        await page.Keyboard.PressAsync("Home");
        Assert.AreEqual("0", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')"));
        await page.Keyboard.PressAsync("ArrowRight");
        Assert.AreEqual("1", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')"));
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForFunctionAsync(
            "() => document.querySelector(\"[data-region='nav'] [data-testid='document-page-navigator-item'][data-page-index='1']\")?.getAttribute('aria-current') === 'page'",
            null,
            new PageWaitForFunctionOptions { Timeout = 10_000 });

        // The reader scrolls the document: the active page moves, the focus stays on the thumbnail button the reader is on.
        await items.Nth(1).FocusAsync();
        await page.Mouse.MoveAsync(900, 600);
        await page.Mouse.WheelAsync(0, 4_000);
        await page.WaitForFunctionAsync(
            "() => Number(document.querySelector(\"[data-region='nav'] [data-testid='document-page-navigator-item'][aria-current='page']\")?.getAttribute('data-page-index') || '0') >= 2",
            null,
            new PageWaitForFunctionOptions { Timeout = 10_000 });
        Assert.AreEqual("1", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-page-index')"), "following the scroll never moves the focus");
        AssertNoClientErrors(errors, "thumbnail keyboard");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The paper of a thumbnail is the document's page in BOTH themes: the sampled paper pixel is the same white in light and dark")]
    public async Task Paper_IsTheSameInLightAndDark()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport");
        await WaitForThumbnailAsync(page, 0, "painted");
        var light = await ReadThumbnailAsync(page, 0);
        await SetDemoDarkAsync(page, true);
        await WaitForThumbnailAsync(page, 0, "painted");
        var dark = await ReadThumbnailAsync(page, 0);

        Assert.IsTrue(light.PaperPixel.All(channel => channel >= 240), $"light paper is white, got {string.Join(",", light.PaperPixel)}");
        CollectionAssert.AreEqual(light.PaperPixel, dark.PaperPixel, "the dark theme does not tint the page");
        Assert.IsFalse(string.IsNullOrWhiteSpace(dark.FrameColor), "the paper edge is a token in the dark theme too");
        AssertNoClientErrors(errors, "paper parity");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Tablet: the Pages tab of the side sheet pictures the pages too, and closing the sheet detaches the module")]
    public async Task Tablet_PagesSheet_ShowsThumbnails()
    {
        var (page, errors) = await OpenCanvasHostAsync(900, 1000, "height=viewport");
        Assert.AreEqual("tablet", await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-layout"));
        await page.GetByTestId("document-side-panel-edge-toggle").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-side-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-side-panel-tab-pages").First.ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid='document-page-navigator'] .tm-document-page-navigator__thumbnail[data-thumbnail-state='painted']").First)
            .ToBeVisibleAsync(new() { Timeout = 20_000 });
        var canvases = await page.Locator("[data-testid='document-page-navigator'] .tm-document-page-navigator__thumbnail > canvas").CountAsync();
        Assert.IsTrue(canvases >= 1, "at least the visible pages are painted");
        AssertNoClientErrors(errors, "tablet pages sheet");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The thumbnail of a page is faithful to the main canvas: the ink of thumbnail N matches the ink of the mounted page N (60+ page document, pages 1 and 2)")]
    public async Task Thumbnails_AreFaithfulToTheMainCanvas_OnTheLongDocument()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport&pageFit=off");
        await WaitForThumbnailAsync(page, 0, "painted");
        await WaitForThumbnailAsync(page, 1, "painted");
        // Scroll the main canvas to page 2 so both pages are mounted with their own painted content layer.
        await page.Locator("[data-testid='document-page-navigator-item'][data-page-index='1']").First.ClickAsync();
        await page.WaitForFunctionAsync(
            "() => !!document.querySelector('[data-testid=\"document-canvas-page\"][data-page-index=\"1\"]')",
            null,
            new PageWaitForFunctionOptions { Timeout = 15_000 });
        await page.WaitForTimeoutAsync(800);

        foreach (var index in new[] { 0, 1 })
        {
            var thumbnailInk = await ReadThumbnailInkAsync(page, index);
            var mainInk = await ReadMainPageInkAsync(page, index);
            TestContext.WriteLine($"page {index + 1}: thumbnail ink {thumbnailInk:F5}, main canvas ink {mainInk:F5}");
            Assert.IsTrue(mainInk > 0, $"the mounted page {index + 1} has content");
            Assert.IsTrue(Math.Abs(thumbnailInk - mainInk) <= mainInk * 0.3 + 0.0005, $"page {index + 1}: the thumbnail's ink {thumbnailInk:F5} is within 30% of the main canvas's {mainInk:F5}");
        }

        // Page 2 is a sparse page of this document (the seed lays a few lines at its foot): the picture says so, the same as the canvas does.
        AssertNoClientErrors(errors, "thumbnail fidelity");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The print preview's page strip: every thumbnail is a TALL page card, its canvas has the same ratio as its box (never stretched)")]
    public async Task PrintPreview_Thumbnails_AreNotDistorted()
    {
        var (page, errors) = await OpenCanvasHostAsync(1920, 1080, "height=viewport");
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-open-print-preview");
        await page.WaitForFunctionAsync(
            "() => document.querySelectorAll(\"[data-testid='document-print-preview-pages'] .tm-document-page-navigator__thumbnail[data-thumbnail-state='painted']\").length >= 2",
            null,
            new PageWaitForFunctionOptions { Timeout = 30_000 });

        var boxes = await page.EvaluateAsync<double[][]>(
            """
            () => Array.from(document.querySelectorAll("[data-testid='document-print-preview-pages'] .tm-document-page-navigator__thumbnail[data-thumbnail-state='painted']"))
                .map(s => { const r = s.getBoundingClientRect(); const c = s.querySelector('canvas'); const cr = c.getBoundingClientRect(); return [r.width, r.height, c.width, c.height, cr.width, cr.height]; })
            """);
        Assert.IsTrue(boxes.Length >= 2);
        foreach (var box in boxes)
        {
            Assert.IsTrue(box[1] > box[0], $"the card is taller than wide ({box[0]} x {box[1]})");
            Assert.IsTrue(Math.Abs(box[4] / box[5] - box[2] / box[3]) < 0.03, $"the canvas is displayed at its own ratio ({box[4]} x {box[5]} for a {box[2]} x {box[3]} bitmap)");
            Assert.IsTrue(Math.Abs(box[4] / box[5] - box[0] / box[1]) < 0.04, "and fills its card without bands");
        }

        AssertNoClientErrors(errors, "print preview thumbnails");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phone: the Pages sheet reflows the grid, never scrolls sideways and never cuts a page label (60+ pages)")]
    public async Task Phone_PagesSheet_ReflowsTheGrid_WithoutHorizontalScroll_OrTruncatedLabels()
    {
        var context = await CreateContextAsync(ContextOptions(390, 844, true));
        var page = await context.NewPageAsync();
        var errors = CollectErrors(page);
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&height=viewport", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 60_000);
        await page.GetByTestId("document-mobile-action-bar").Locator(".tm-mobile-action-bar__more").ClickAsync();
        await page.GetByTestId("document-mobile-pages").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelectorAll(\"[data-testid='document-page-navigator'] .tm-document-page-navigator__thumbnail[data-thumbnail-state='painted']\").length >= 3",
            null,
            new PageWaitForFunctionOptions { Timeout = 30_000 });

        var probe = await page.EvaluateAsync<double[]>(
            """
            () => {
                const nav = document.querySelector("[data-testid='document-page-navigator']");
                let el = nav;
                while (el && !(el.scrollWidth > 0 && getComputedStyle(el).overflowY !== 'visible')) el = el.parentElement;
                const labels = Array.from(nav.querySelectorAll('.tm-document-page-navigator__label'));
                const cols = new Set(Array.from(nav.querySelectorAll('.tm-document-page-navigator__thumbnail')).map(t => Math.round(t.getBoundingClientRect().left))).size;
                return [el ? el.scrollWidth - el.clientWidth : 0, labels.filter(l => l.scrollWidth > l.clientWidth + 1).length, cols, document.documentElement.scrollWidth - document.documentElement.clientWidth];
            }
            """);
        Assert.IsTrue(probe[0] <= 1, $"the sheet does not scroll sideways ({probe[0]} px)");
        Assert.AreEqual(0, probe[1], "no page label is cut with an ellipsis");
        Assert.IsTrue(probe[2] >= 2 && probe[2] <= 5, $"the grid reflowed to {probe[2]} columns on a phone");
        Assert.IsTrue(probe[3] <= 1, "the page does not scroll sideways");
        AssertNoClientErrors(errors, "phone pages sheet");
        await context.CloseAsync();
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task<(IPage Page, List<string> Errors)> OpenCanvasHostAsync(int width, int height, string query)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, false));
        var page = await context.NewPageAsync();
        var errors = CollectErrors(page);
        await GotoAppReadyAsync(page, $"{BaseUrl}/canvas-engine-host?documentId={LongDocumentId}&showToolbar=true&preferLocalDraft=false&{query}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
                && document.querySelector('[data-testid="document-ribbon-tab-view"]')
            """, 60_000);
        await UnfoldNavigationAsync(page);
        await page.WaitForTimeoutAsync(500);
        return (page, errors);
    }

    private static async Task UnfoldNavigationAsync(IPage page)
    {
        var expand = page.GetByTestId("document-navigation-expand");
        if (await expand.CountAsync() > 0 && await expand.IsVisibleAsync())
        {
            await expand.ClickAsync();
        }
    }

    private static List<string> CollectErrors(IPage page)
    {
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"console: {message.Text}");
            }
        };
        return errors;
    }

    private static void AssertNoClientErrors(List<string> errors, string context)
        => Assert.AreEqual(0, errors.Count, $"{context}: no console or page error expected, got: {string.Join(" | ", errors.Take(5))}");

    private static async Task WaitForThumbnailAsync(IPage page, int pageIndex, string state)
    {
        try
        {
            await page.WaitForFunctionAsync(
                """
                args => document.querySelector(`[data-region='nav'] .tm-document-page-navigator__thumbnail[data-page-index='${args.index}']`)?.getAttribute('data-thumbnail-state') === args.state
                """,
                new { index = pageIndex, state },
                new PageWaitForFunctionOptions { Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            var dump = await page.EvaluateAsync<string>(
                """
                () => JSON.stringify(Array.from(document.querySelectorAll("[data-region='nav'] .tm-document-page-navigator__thumbnail"))
                    .map(s => `${s.getAttribute('data-page-index')}:${s.getAttribute('data-thumbnail-state')}:${s.querySelector('canvas') ? 'c' : '-'}`))
                """);
            var scroller = await page.EvaluateAsync<string>(
                """
                () => {
                    let el = document.querySelector("[data-region='nav'] .tm-document-page-navigator__list");
                    const chain = [];
                    while (el) { const cs = getComputedStyle(el); chain.push(`${el.tagName}.${(el.className || '').toString().split(' ')[0]} oy=${cs.overflowY} sh=${el.scrollHeight} ch=${el.clientHeight} st=${Math.round(el.scrollTop)}`); el = el.parentElement; if (chain.length > 8) break; }
                    return chain.join(' | ') + ' winY=' + window.scrollY;
                }
                """);
            Assert.Fail($"thumbnail {pageIndex} never reached '{state}'; scroller chain: {scroller}; slots: {dump.Substring(0, Math.Min(dump.Length, 400))}");
        }
    }

    // The longest gap between two animation frames (a frozen UI shows up as one huge gap).
    private static Task ScrollNavigatorAsync(IPage page, string where)
        => page.EvaluateAsync(
            """
            where => {
                const list = document.querySelector("[data-region='nav'] .tm-document-page-navigator__list");
                let el = list;
                while (el && !((getComputedStyle(el).overflowY === 'auto' || getComputedStyle(el).overflowY === 'scroll') && el.scrollHeight > el.clientHeight + 1)) el = el.parentElement;
                if (!el) {
                    // the column is as tall as its list: the page scrolls it
                    const top = list.getBoundingClientRect().top + window.scrollY;
                    const target = where === 'start' ? 0 : where === 'end' ? top + list.getBoundingClientRect().height : window.scrollY + window.innerHeight * 0.9;
                    window.scrollTo(0, target);
                    return;
                }
                el.scrollTop = where === 'start' ? 0 : where === 'end' ? el.scrollHeight : el.scrollTop + el.clientHeight * 0.9;
            }
            """,
            where);

    private static Task InstallFrameGapProbeAsync(IPage page)
        => page.EvaluateAsync("""
            () => {
                window.__tmFrameGap = { max: 0, last: performance.now() };
                const tick = now => {
                    window.__tmFrameGap.max = Math.max(window.__tmFrameGap.max, now - window.__tmFrameGap.last);
                    window.__tmFrameGap.last = now;
                    requestAnimationFrame(tick);
                };
                requestAnimationFrame(tick);
            }
            """);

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

    // The mean ink (0 = white page, 1 = black) of the thumbnail canvas of a page.
    private static Task<double> ReadThumbnailInkAsync(IPage page, int pageIndex)
        => page.EvaluateAsync<double>(
            """
            index => {
                const c = document.querySelector(`[data-region='nav'] .tm-document-page-navigator__thumbnail[data-page-index='${index}'] canvas`);
                const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
                let sum = 0;
                for (let i = 0; i < d.length; i += 4) sum += 1 - (0.299 * d[i] + 0.587 * d[i + 1] + 0.114 * d[i + 2]) / 255;
                return sum / (d.length / 4);
            }
            """,
            pageIndex);

    // The mean ink of the mounted page's own content layer (its alpha: the layer is painted on a transparent canvas over the page background).
    private static Task<double> ReadMainPageInkAsync(IPage page, int pageIndex)
        => page.EvaluateAsync<double>(
            """
            index => {
                const c = document.querySelector(`[data-testid='document-canvas-page'][data-page-index='${index}'] canvas[data-canvas-layer='content']`);
                const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
                let sum = 0;
                for (let i = 3; i < d.length; i += 4) sum += d[i] / 255;
                return sum / (d.length / 4);
            }
            """,
            pageIndex);

    private static async Task<ThumbnailProbe> ReadThumbnailAsync(IPage page, int pageIndex)
    {
        var json = await page.EvaluateAsync<string>(
            """
            index => {
                const span = document.querySelector(`[data-region='nav'] .tm-document-page-navigator__thumbnail[data-page-index='${index}']`);
                const canvas = span?.querySelector('canvas');
                const rect = span.getBoundingClientRect();
                let nonWhite = 0, hash = 0, paper = [0, 0, 0];
                if (canvas && canvas.width > 0) {
                    const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
                    for (let i = 0; i < data.length; i += 4) {
                        if (data[i] < 245 || data[i + 1] < 245 || data[i + 2] < 245) nonWhite++;
                        hash = (Math.imul(hash, 31) + data[i] + (data[i + 1] << 8) + (data[i + 2] << 16)) | 0;
                    }
                    const at = (x, y) => Array.from(canvas.getContext('2d').getImageData(x, y, 1, 1).data).slice(0, 3);
                    paper = at(Math.max(1, Math.floor(canvas.width * 0.04)), Math.max(1, Math.floor(canvas.height * 0.04)));
                }
                return JSON.stringify({
                    state: span.getAttribute('data-thumbnail-state') || '',
                    revision: span.getAttribute('data-thumbnail-revision') || '0',
                    canvasWidth: canvas ? canvas.width : 0,
                    canvasHeight: canvas ? canvas.height : 0,
                    cssWidth: rect.width,
                    cssHeight: rect.height,
                    nonWhitePixels: nonWhite,
                    pixelHash: hash,
                    paperPixel: paper,
                    spanAriaHidden: span.getAttribute('aria-hidden') || '',
                    frameColor: getComputedStyle(span).borderTopColor,
                });
            }
            """,
            pageIndex);
        return JsonSerializer.Deserialize<ThumbnailProbe>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private sealed record ThumbnailProbe(
        string State,
        string Revision,
        int CanvasWidth,
        int CanvasHeight,
        double CssWidth,
        double CssHeight,
        int NonWhitePixels,
        int PixelHash,
        int[] PaperPixel,
        string SpanAriaHidden,
        string FrameColor);
}
