using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 31 (decision <c>DE-PHONE-READING-REFLOW</c>): a phone reads the document in the READING REFLOW - the engine lays the same model out at the width
/// of the column, so the body text is at least 16 CSS px, nothing scrolls sideways and the caret, the selection, the find highlight and the markers sit on the text. The zoom pill
/// switches between Reflow and Fit page (back to today's scaled A4 page) and the reader keeps their place; a tablet and a desktop never see the reflow; the export, the page count and
/// the page images stay the paged A4 page. The layout itself is pinned by the node tests (<c>reflow-layout.test.mjs</c>, <c>interop-reflow.test.mjs</c>); this class pins what a real browser
/// does with it.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase31E2ETests : WasmTestBase
{
    private static readonly (string Name, int Width, int Height)[] PhoneViewports = [("390", 390, 844), ("320", 320, 640)];

    private const string EnginePrelude =
        """
        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
        const handle = host?.getAttribute('data-canvas-engine-handle') || '';
        const interop = window.__tmCanvasInterop;
        const engine = interop.getEngineForTest(handle);
        """;

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private async Task<(IPage Page, List<string> Errors)> OpenAsync(string documentId, int width, int height, bool touch = true, string extraQuery = "", string route = "/document-editor")
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"console: {message.Text}");
            }
        };

        var url = route == "/document-editor"
            ? $"{BaseUrl}{route}?bounded=false&documentId={documentId}{extraQuery}"
            : OpenUrl(BaseUrl, documentId, route);
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-review"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        return (page, errors);
    }

    private static Task WaitForReflowAsync(IPage page, bool on)
        => WaitForPredicateAsync(
            page,
            $"() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-reflow') === '{(on ? "true" : "false")}'",
            20_000);

    // The galley has been laid out at the column and painted: the first page is as wide as the column the engine measured and the view has settled.
    private static Task SettleAsync(IPage page)
        => page.EvaluateAsync(
            """
            () => new Promise(resolve => {
                const read = () => {
                    const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                    const pageEl = document.querySelector('[data-testid="document-canvas-page"]');
                    return root?.getAttribute('data-canvas-zoom-percent') + '|' + Math.round(pageEl?.getBoundingClientRect().width || 0) + '|' + Math.round(pageEl?.getBoundingClientRect().top || 0);
                };
                let last = read();
                let stable = 0;
                const tick = () => {
                    const now = read();
                    stable = now === last ? stable + 1 : 0;
                    last = now;
                    if (stable >= 12) { resolve(); } else { requestAnimationFrame(tick); }
                };
                requestAnimationFrame(tick);
            })
            """);

    [TestMethod]
    [Description("A phone opens in the reading reflow: the body text is at least 16 css px, the page is as wide as the column and nothing scrolls sideways - at 390 and 320 px")]
    public async Task Phone_DefaultView_IsTheReadingReflow_AtReadableSize_WithoutSidewaysScroll()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height);
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);

            var measure = await CanvasInteropBridge.EvaluateAsync<JsonElement>(page, "() => {" + EnginePrelude +
                """
                const scale = Number(engine.lastRender.view.zoomScale) || 1;
                // text runs are words: the body text is the most common font size of the runs of 3+ characters
                const counts = new Map();
                for (const c of engine.lastRender.displayList.commands) {
                    if (c.type === 'textRun' && c.style?.fontSize && (c.text || '').trim().length >= 3) { counts.set(c.style.fontSize, (counts.get(c.style.fontSize) || 0) + 1); }
                }
                const common = [...counts.entries()].sort((a, b) => b[1] - a[1])[0];
                const run = common ? { style: { fontSize: common[0] } } : null;
                const el = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const p = document.querySelector('[data-testid="document-canvas-page"]').getBoundingClientRect();
                return {
                    scale,
                    bodyPx: run ? run.style.fontSize * scale : 0,
                    pageWidth: p.width, pageLeft: p.left, pageRight: p.right,
                    columnLeft: el.getBoundingClientRect().left + el.clientLeft, columnWidth: el.clientWidth, scrollWidth: el.scrollWidth,
                    logicalWidth: Number(document.querySelector('[data-testid="document-canvas-page"]').getAttribute('data-canvas-page-logical-width')),
                    preset: document.querySelector('[data-testid="document-canvas-engine-root"]').getAttribute('data-canvas-zoom-preset'),
                    pageFit: document.querySelector('.tm-document-editor').hasAttribute('data-page-fit'),
                    docScroll: document.documentElement.scrollWidth, inner: window.innerWidth,
                };
                }
                """);
            var bodyPx = measure.GetProperty("bodyPx").GetDouble();
            Assert.IsTrue(bodyPx >= 15.95, $"{name}: the body text is at least 16 css px (it is {bodyPx:0.##} px at scale {measure.GetProperty("scale").GetDouble():0.##})");
            Assert.IsTrue(measure.GetProperty("scale").GetDouble() >= 1, $"{name}: the reading view never shrinks the type");
            Assert.IsTrue(measure.GetProperty("pageWidth").GetDouble() >= 0.9 * measure.GetProperty("columnWidth").GetDouble(), $"{name}: the page fills the column: {measure}");
            Assert.IsTrue(measure.GetProperty("pageRight").GetDouble() <= measure.GetProperty("columnLeft").GetDouble() + measure.GetProperty("columnWidth").GetDouble() + 1, $"{name}: the page sits inside the column: {measure}");
            Assert.IsTrue(measure.GetProperty("scrollWidth").GetDouble() <= measure.GetProperty("columnWidth").GetDouble() + 1, $"{name}: no sideways scroll in the document column: {measure}");
            Assert.IsTrue(measure.GetProperty("docScroll").GetDouble() <= measure.GetProperty("inner").GetDouble() + 1, $"{name}: no sideways scroll of the page: {measure}");
            Assert.IsTrue(measure.GetProperty("logicalWidth").GetDouble() < 794, $"{name}: the page is laid out at the column width, not at A4: {measure}");
            Assert.IsFalse(measure.GetProperty("pageFit").GetBoolean(), $"{name}: the page is not a fitted A4 page");

            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await Assertions.Expect(page.GetByTestId("document-zoom-pill-reflow")).ToBeVisibleAsync(new() { Timeout = 10_000 });
            Assert.AreEqual("true", await page.GetByTestId("document-zoom-pill-reflow").GetAttributeAsync("aria-checked"), $"{name}: Reflow is the checked entry");
            Assert.AreEqual("false", await page.GetByTestId("document-zoom-pill-fit-page").GetAttributeAsync("aria-checked"));
            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("In the reflow the caret, a range selection and the find highlight sit on their text, to the pixel, and the revision / comment markers sit on their text lines")]
    public async Task Phone_Reflow_CaretSelectionFindAndMarkers_SitOnTheText()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height);
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);

            var blockId = await page.EvaluateAsync<string>(
                """
                () => {
                    const node = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => (n.getAttribute('data-canvas-text') || '').trim().length >= 5 && n.getBoundingClientRect().height > 8);
                    node.scrollIntoView({ block: 'center', behavior: 'instant' });
                    return node.getAttribute('data-block-id');
                }
                """);
            await page.WaitForTimeoutAsync(500);

            // a range selection: every highlighted rectangle lies on a text rectangle of that block
            await CanvasInteropBridge.EvaluateAsync<string>(page, "blockId => {" + EnginePrelude + " return interop.selectTextRange(handle, blockId, 0, 10) || ''; }", blockId);
            await WaitForPredicateAsync(page, "() => document.querySelectorAll('[data-testid=\"document-canvas-selection-rect\"]').length >= 1", 10_000);
            var selection = await page.EvaluateAsync<JsonElement>(ProbeOverlayOnText("document-canvas-selection-rect"), blockId);
            Assert.IsTrue(selection.GetProperty("count").GetInt32() >= 1, $"{name}: the selection is painted");
            Assert.IsTrue(selection.GetProperty("allOnText").GetBoolean(), $"{name}: every selection rectangle lies on the text of its block: {selection}");

            // the caret: a collapsed selection inside the block puts the caret on one of its text lines
            await CanvasInteropBridge.EvaluateAsync<string>(page, "blockId => {" + EnginePrelude + " return interop.selectTextRange(handle, blockId, 3, 3) || ''; }", blockId);
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-caret\"]') !== null", 10_000);
            var caret = await page.EvaluateAsync<JsonElement>(ProbeOverlayOnText("document-canvas-caret"), blockId);
            Assert.IsTrue(caret.GetProperty("allOnText").GetBoolean(), $"{name}: the caret sits on a line of its block: {caret}");

            // find: the active match is highlighted on text
            await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return interop.execCommand(handle, 'find', JSON.stringify({ query: 'text' })); }");
            await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-search-active\"]') !== null", 10_000);
            await page.WaitForTimeoutAsync(700);
            var find = await page.EvaluateAsync<JsonElement>(
                """
                () => {
                    const hit = document.querySelector('[data-testid="document-canvas-search-active"]').getBoundingClientRect();
                    const cx = hit.left + hit.width / 2, cy = hit.top + hit.height / 2;
                    const on = [...document.querySelectorAll('[data-canvas-text-rect]')].some(n => {
                        const r = n.getBoundingClientRect();
                        return cx >= r.left - 2 && cx <= r.right + 2 && cy >= r.top - 2 && cy <= r.bottom + 2;
                    });
                    return { on, width: hit.width, height: hit.height };
                }
                """);
            Assert.IsTrue(find.GetProperty("on").GetBoolean(), $"{name}: the active find highlight sits on text: {find}");
            Assert.IsTrue(find.GetProperty("width").GetDouble() > 4 && find.GetProperty("height").GetDouble() > 8, $"{name}: and has a real size: {find}");

            // the markers of the comment and the three revisions
            await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " return interop.execCommand(handle, 'find', JSON.stringify({ query: '' })); }");
            await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-engine-host\"]').scrollTo({ top: 0, behavior: 'instant' })");
            await page.EvaluateAsync("() => window.scrollTo({ top: 0, behavior: 'instant' })");
            await page.WaitForTimeoutAsync(500);
            var markers = await page.EvaluateAsync<string>(
                """
                () => {
                    const out = [];
                    for (const kind of ['comment', 'revision']) {
                        for (const m of document.querySelectorAll(`[data-testid="document-canvas-${kind}-marker"]`)) {
                            const mr = m.getBoundingClientRect();
                            const block = m.getAttribute('data-block-id');
                            const rects = [...document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${block}"]`)].map(r => r.getBoundingClientRect());
                            if (!rects.length) continue;
                            const cy = mr.top + mr.height / 2;
                            out.push({ kind, onLine: rects.some(r => cy >= r.top - 2 && cy <= r.bottom + 2) });
                        }
                    }
                    return JSON.stringify(out);
                }
                """);
            using var markerDoc = JsonDocument.Parse(markers);
            Assert.IsTrue(markerDoc.RootElement.GetArrayLength() >= 1, $"{name}: the document has comment / revision markers: {markers}");
            foreach (var marker in markerDoc.RootElement.EnumerateArray())
            {
                Assert.IsTrue(marker.GetProperty("onLine").GetBoolean(), $"{name}: a {marker.GetProperty("kind")} marker sits on its text line: {markers}");
            }

            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    // Every element of the given test id lies on (inside, within 3 px) the union of the text rectangles of the block, horizontally, and overlaps one of its lines vertically.
    private static string ProbeOverlayOnText(string testId) =>
        $$"""
        blockId => {
            const rects = [...document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${blockId}"]`)].map(r => r.getBoundingClientRect());
            const items = [...document.querySelectorAll('[data-testid="{{testId}}"]')].map(e => e.getBoundingClientRect());
            const left = Math.min(...rects.map(r => r.left)), right = Math.max(...rects.map(r => r.right));
            const allOnText = items.length > 0 && items.every(i => {
                const cy = i.top + i.height / 2;
                return i.left >= left - 3 && i.right <= right + 3 && rects.some(r => cy >= r.top - 2 && cy <= r.bottom + 2);
            });
            return { count: items.length, allOnText, left, right, items: items.map(i => [Math.round(i.left), Math.round(i.top), Math.round(i.width), Math.round(i.height)]) };
        }
        """;

    [TestMethod]
    [Description("The zoom pill moves between Reflow and Fit page (today's scaled A4 page, with the page furniture) and the reader stays at the same block")]
    public async Task Phone_ZoomPill_SwitchesBetweenReflowAndFitPage_AndKeepsTheReadingPlace()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync("phase-22-canvas-performance", width, height, route: "/canvas-engine-host");
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);

            // scroll well into the document and remember the block at the top of the view
            await ScrollIntoTheDocumentAsync(page);
            var before = await ReadReadingBlockAsync(page);
            Assert.IsFalse(string.IsNullOrEmpty(before), $"{name}: a block is at the top of the view");
            Assert.AreNotEqual("paragraph-0", before, $"{name}: the reader is well into the document");

            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await page.GetByTestId("document-zoom-pill-fit-page").ClickAsync();
            await WaitForReflowAsync(page, on: false);
            await SettleAsync(page);
            await Assertions.Expect(page.Locator(".tm-document-editor").First).ToHaveAttributeAsync("data-page-fit", "true", new() { Timeout = 10_000 });
            var fitted = await page.EvaluateAsync<double>("() => Number(document.querySelector('[data-testid=\"document-canvas-engine-root\"]').getAttribute('data-canvas-zoom-percent'))");
            Assert.IsTrue(fitted < 60, $"{name}: Fit page is the scaled A4 page again ({fitted} %)");
            Assert.AreEqual(794d, await page.EvaluateAsync<double>("() => Number(document.querySelector('[data-testid=\"document-canvas-page\"]').getAttribute('data-canvas-page-logical-width'))"), 0.5, $"{name}: the page is A4 again");
            await page.WaitForTimeoutAsync(600);
            var inFitPage = await ReadReadingBlockAsync(page);
            AssertSameReadingPlace(before, inFitPage, 3, $"{name}: the reader stays at the same place when the page comes back");

            await page.GetByTestId("document-zoom-pill-button").ClickAsync();
            await page.GetByTestId("document-zoom-pill-reflow").ClickAsync();
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);
            await page.WaitForTimeoutAsync(600);
            var backInReflow = await ReadReadingBlockAsync(page);
            AssertSameReadingPlace(before, backInReflow, 3, $"{name}: and again when the reflow comes back");

            CollectionAssert.AreEqual(Array.Empty<string>(), errors, $"{name}: no console or page error");
            await page.Context.CloseAsync();
        }
    }

    // The progressive layout is finished first (the document height is real), then the reader scrolls to the middle of the first half: a place that can be restored to the top
    // of the view (the end of a document cannot - the browser clamps the scroll there).
    private static async Task ScrollIntoTheDocumentAsync(IPage page)
    {
        await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " engine.render({ fullLayout: true }); return 'ok'; }");
        await page.WaitForTimeoutAsync(600);
        await page.EvaluateAsync("() => window.scrollTo({ top: Math.max(0, document.documentElement.scrollHeight * 0.4), behavior: 'instant' })");
        await page.WaitForTimeoutAsync(900);
    }

    // Blocks are named <prefix><n>; the paged view reads "the first text under the edge" from the DOM while the reflow reads its block anchor, so a few lines of difference is the
    // same place (the paragraphs of the performance document are one or two lines).
    private static void AssertSameReadingPlace(string expected, string actual, int tolerance, string message)
    {
        static int Number(string id) => int.TryParse(new string(id.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()), out var n) ? n : int.MinValue;
        Assert.IsFalse(string.IsNullOrEmpty(actual), message + " (no block)");
        Assert.IsTrue(Math.Abs(Number(expected) - Number(actual)) <= tolerance, $"{message}: {expected} -> {actual}");
    }

    private static Task<string> ReadReadingBlockAsync(IPage page)
        => CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude +
            """
            const scroller = engine.resolveReadingScroller();
            const anchor = scroller ? (engine.lastRender.view.reflow ? engine.captureReflowAnchor(scroller) : null) : null;
            if (anchor) { return anchor.blockId; }
            // in the paged view the same block is read from the page + layout: the first text block whose bottom is below the view edge
            const viewTop = scroller.isDocument ? 0 : scroller.element.getBoundingClientRect().top;
            const ribbon = document.querySelector('.tm-document-editor__ribbon')?.getBoundingClientRect();
            const edge = Math.max(viewTop, ribbon && ribbon.top <= 1 ? ribbon.bottom : 0);
            for (const node of document.querySelectorAll('[data-canvas-text-rect]')) {
                if (node.getBoundingClientRect().bottom > edge + 0.5 && (node.getAttribute('data-canvas-text') || '').trim()) { return node.getAttribute('data-block-id'); }
            }
            return '';
            }
            """);

    [TestMethod]
    [Description("A resize inside the phone range (390 -> 320) lays the galley out again and the reader stays at the same block")]
    public async Task Phone_Resize_RelaysTheGalleyOut_AndKeepsTheReadingPlace()
    {
        var (page, errors) = await OpenAsync("phase-22-canvas-performance", 390, 844, route: "/canvas-engine-host");
        await WaitForReflowAsync(page, on: true);
        await SettleAsync(page);
        var widthBefore = await page.EvaluateAsync<double>("() => Number(document.querySelector('[data-testid=\"document-canvas-page\"]').getAttribute('data-canvas-page-logical-width'))");
        await ScrollIntoTheDocumentAsync(page);
        var before = await ReadReadingBlockAsync(page);

        await page.SetViewportSizeAsync(320, 640);
        await WaitForPredicateAsync(page, "w => Number(document.querySelector('[data-testid=\"document-canvas-page\"]')?.getAttribute('data-canvas-page-logical-width')) < w - 20", widthBefore, 20_000);
        await SettleAsync(page);
        await page.WaitForTimeoutAsync(700);

        var after = await ReadReadingBlockAsync(page);
        AssertSameReadingPlace(before, after, 1, "the reader stays at the same place across the relayout");
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth + 1"), "still no sideways scroll");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("PhoneReadingMode=FitPage keeps today's scaled A4 page on a phone")]
    public async Task Phone_FitPageMode_KeepsTheScaledPage()
    {
        var (page, errors) = await OpenAsync(RevisionsDocumentId, 390, 844, extraQuery: "&phoneReading=fitpage");
        await page.WaitForTimeoutAsync(1200);

        Assert.AreEqual("false", await page.Locator("[data-testid='document-canvas-engine-root']").GetAttributeAsync("data-canvas-reflow"));
        await Assertions.Expect(page.Locator(".tm-document-editor").First).ToHaveAttributeAsync("data-page-fit", "true", new() { Timeout = 10_000 });
        var percent = await page.EvaluateAsync<double>("() => Number(document.querySelector('[data-testid=\"document-canvas-engine-root\"]').getAttribute('data-canvas-zoom-percent'))");
        Assert.IsTrue(percent < 60, $"the page is the fitted A4 page ({percent} %)");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("A tablet and a desktop never lay the text out in the reflow")]
    public async Task TabletAndDesktop_AreNotReflowed()
    {
        foreach (var (width, height, touch) in new[] { (820, 1180, true), (1440, 900, false) })
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height, touch);
            await page.WaitForTimeoutAsync(1000);
            Assert.AreEqual("false", await page.Locator("[data-testid='document-canvas-engine-root']").GetAttributeAsync("data-canvas-reflow"), $"{width}: no reflow");
            Assert.AreEqual(794d, await page.EvaluateAsync<double>("() => Number(document.querySelector('[data-testid=\"document-canvas-page\"]').getAttribute('data-canvas-page-logical-width'))"), 0.5, $"{width}: the page is A4");
            await page.Context.CloseAsync();
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        }
    }

    [TestMethod]
    [Description("While the phone reads in the reflow the export snapshot, the page images and the page count are still the paged A4 pages, and the model is untouched")]
    public async Task Phone_Reflow_KeepsTheExportAndThePagesA4_AndTheModelUntouched()
    {
        var (page, errors) = await OpenAsync("phase-22-canvas-performance", 390, 844, route: "/canvas-engine-host");
        await WaitForReflowAsync(page, on: true);

        var result = await CanvasInteropBridge.EvaluateAsync<JsonElement>(page, "() => {" + EnginePrelude +
            """
            engine.render({ fullLayout: true });
            const model = interop.getModelJson(handle);
            const snapshot = JSON.parse(interop.getLayoutSnapshotJson(handle));
            const metrics = JSON.parse(interop.getPageMetricsJson(handle));
            const image = JSON.parse(interop.exportPageImage(handle, 0, JSON.stringify({ scale: 1 })));
            const galley = engine.lastRender.displayList.pages;
            return {
                reflow: engine.isReflowActive(),
                snapshotWidth: snapshot.pages[0].width, snapshotPages: snapshot.pageCount,
                totalPages: metrics.totalPages, imageWidth: image.width,
                galleyChunks: galley.length, galleyWidth: galley[0].width,
                modelStable: interop.getModelJson(handle) === model,
            };
            }
            """);
        Assert.IsTrue(result.GetProperty("reflow").GetBoolean(), "the screen is the reflow");
        Assert.AreEqual(794d, result.GetProperty("snapshotWidth").GetDouble(), 0.5, "the print snapshot is A4");
        Assert.AreEqual(794d, result.GetProperty("imageWidth").GetDouble(), 0.5, "a page image is A4");
        Assert.AreEqual(result.GetProperty("snapshotPages").GetInt32(), result.GetProperty("totalPages").GetInt32(), "the page count is the paged one");
        Assert.IsTrue(result.GetProperty("galleyWidth").GetDouble() < 600, $"while the screen is the galley: {result}");
        Assert.IsTrue(result.GetProperty("modelStable").GetBoolean(), "the model is untouched");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Review round: a table in the 320 px reflow keeps every word whole (no 'propertie|s'), and the 320 px line holds at least about 30 characters")]
    public async Task Phone320_TableWordsStayWhole_AndTheLineIsReadable()
    {
        var (page, errors) = await OpenAsync("table-demo", 320, 640);
        await WaitForReflowAsync(page, on: true);
        await SettleAsync(page);
        await page.WaitForTimeoutAsync(600);

        var texts = await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('[data-canvas-text-rect]')].map(n => n.getAttribute('data-canvas-text') || '')");
        foreach (var word in new[] { "Alignment", "properties", "Centered" })
        {
            Assert.IsTrue(texts.Any(text => text.Trim() == word), $"the word \"{word}\" is laid out whole: {string.Join("|", texts.Where(t => t.Length > 2))}");
        }

        var perLine = await CanvasInteropBridge.EvaluateAsync<double>(page, "() => {" + EnginePrelude +
            """
            // characters on the FULL lines (every line but the last) of the paragraphs that wrap onto 3+ lines
            let chars = 0, lines = 0;
            for (const block of engine.lastRender.displayList.layout.blocks) {
                if (block.type === 'table' || !Array.isArray(block.lines) || block.lines.length < 3 || block.cell) { continue; }
                for (const line of block.lines.slice(0, -1)) {
                    chars += (line.segments || []).reduce((sum, segment) => sum + String(segment.text || '').length, 0);
                    lines += 1;
                }
            }
            return lines ? chars / lines : 0;
            }
            """);
        Assert.IsTrue(perLine == 0 || perLine >= 28, $"a full line holds {perLine:0.#} characters at 320 px (target about 32)");
        CollectionAssert.AreEqual(Array.Empty<string>(), errors);
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Review round: the galley is edge to edge, its last chunk reaches the bottom of the screen (no island on the workspace) and the last lines clear the zoom pill")]
    public async Task Phone_Galley_IsEdgeToEdge_FillsTheScreen_AndClearsThePill()
    {
        foreach (var (name, width, height) in PhoneViewports)
        {
            var (page, errors) = await OpenAsync(RevisionsDocumentId, width, height);
            await WaitForReflowAsync(page, on: true);
            await SettleAsync(page);
            var edges = await page.EvaluateAsync<JsonElement>(
                """
                () => {
                    const host = document.querySelector('[data-testid="document-canvas-engine-host"]').getBoundingClientRect();
                    const pages = [...document.querySelectorAll('[data-testid="document-canvas-page"]')];
                    const first = pages[0].getBoundingClientRect(), last = pages[pages.length - 1].getBoundingClientRect();
                    return { leftGap: first.left - host.left, rightGap: host.right - first.right, lastBottom: last.bottom, innerHeight: window.innerHeight };
                }
                """);
            Assert.IsTrue(edges.GetProperty("leftGap").GetDouble() <= 10 && edges.GetProperty("rightGap").GetDouble() <= 26, $"{name}: the paper reaches the edges: {edges}");

            await page.Mouse.WheelAsync(0, 0);
            await page.GetByTestId("document-zoom-pill-button").WaitForAsync();
            var shortBottom = await page.EvaluateAsync<double>("() => { const a = document.querySelector('[data-testid=\"document-mobile-action-bar\"]').getBoundingClientRect(); const pages = [...document.querySelectorAll('[data-testid=\"document-canvas-page\"]')]; return pages[pages.length - 1].getBoundingClientRect().bottom - a.top; }");
            Assert.IsTrue(shortBottom >= -2, $"{name}: a short document still ends on paper under the action bar, not on a workspace island ({shortBottom})");
            CollectionAssert.AreEqual(Array.Empty<string>(), errors);
            await page.Context.CloseAsync();
        }

        var (longPage, longErrors) = await OpenAsync("phase-22-canvas-performance", 390, 844, route: "/canvas-engine-host");
        await WaitForReflowAsync(longPage, on: true);
        await CanvasInteropBridge.EvaluateAsync<string>(longPage, "() => {" + EnginePrelude + " engine.render({ fullLayout: true }); return 'ok'; }");
        await longPage.WaitForTimeoutAsync(500);
        await longPage.EvaluateAsync("() => window.scrollTo({ top: document.documentElement.scrollHeight, behavior: 'instant' })");
        await longPage.WaitForTimeoutAsync(1200);
        var clearance = await longPage.EvaluateAsync<JsonElement>(
            """
            () => {
                const pill = document.querySelector('[data-testid="document-zoom-pill-button"]').getBoundingClientRect();
                const texts = [...document.querySelectorAll('[data-canvas-text-rect]')].map(n => n.getBoundingClientRect()).filter(r => r.height > 0 && r.top < window.innerHeight);
                const lowest = Math.max(...texts.map(r => r.bottom));
                return { pillTop: pill.top, textBottom: lowest };
            }
            """);
        Assert.IsTrue(clearance.GetProperty("textBottom").GetDouble() <= clearance.GetProperty("pillTop").GetDouble() + 1, $"the last lines clear the zoom pill: {clearance}");
        CollectionAssert.AreEqual(Array.Empty<string>(), longErrors);
        await longPage.Context.CloseAsync();
    }
}
