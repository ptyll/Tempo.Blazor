using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 25 (overlays and interaction): the review markers keep their text at a fitted scale of about 0.4, the table grid
/// stays inside a 900 px viewport (asserted in <c>DocumentEditorRibbonE2ETests</c>), the image card never lands on the ribbon or the image in
/// the three positions, the zoom pill is an APG menu of radio items on the keyboard, the bounded frame shows no 2 px primary line beside a range selection and the
/// inspector's text tabs are not cut at a 320 px dock.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase25E2ETests : WasmTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    private async Task<IPage> OpenAsync(string url, int width, int height, bool touch)
    {
        var context = await CreateContextAsync(ContextOptions(width, height, touch));
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, url, WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-layout-complete') === 'true'
            """, 60_000);
        await page.WaitForTimeoutAsync(800);
        return page;
    }

    private const string MarkerAlignmentProbe = """
        () => {
            const out = [];
            const pageEl = document.querySelector('[data-testid="document-canvas-page"]');
            for (const kind of ['comment', 'revision']) {
                for (const m of document.querySelectorAll(`[data-testid="document-canvas-${kind}-marker"]`)) {
                    const mr = m.getBoundingClientRect();
                    const block = m.getAttribute('data-block-id');
                    const rects = [...document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${block}"]`)].map(r => r.getBoundingClientRect());
                    if (!rects.length) continue;
                    // the marker's vertical centre lies on a line of its block's text (the text box, within 2 px)
                    const cy = mr.top + mr.height / 2;
                    const onLine = rects.some(r => cy >= r.top - 2 && cy <= r.bottom + 2);
                    out.push({ kind, id: m.getAttribute('data-comment-id') || m.getAttribute('data-revision-id'), markerTop: mr.top, markerH: mr.height, textTop: Math.min(...rects.map(r => r.top)), textBottom: Math.max(...rects.map(r => r.bottom)), onLine,
                        scale: pageEl.getAttribute('data-canvas-page-zoom-scale') });
                }
            }
            return JSON.stringify(out);
        }
        """;

    [TestMethod]
    [Description("At the fitted scale of a phone (about 0.4) every comment and revision marker sits on its text line - the revision markers used to lie on the top edge of the page")]
    public async Task Markers_AtTheFittedScale_SitOnTheirText()
    {
        foreach (var (width, height, touch) in new[] { (390, 844, true), (820, 1180, true), (1440, 900, false) })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", width, height, touch);
            using var doc = JsonDocument.Parse(await page.EvaluateAsync<string>(MarkerAlignmentProbe));
            var markers = doc.RootElement.EnumerateArray().ToList();
            Assert.IsTrue(markers.Count(m => m.GetProperty("kind").GetString() == "revision") >= 3, $"{width}: the three pending revisions have markers: {doc.RootElement}");
            Assert.IsTrue(markers.Count(m => m.GetProperty("kind").GetString() == "comment") >= 1, $"{width}: the comment has a marker");
            foreach (var marker in markers)
            {
                Assert.IsTrue(marker.GetProperty("onLine").GetBoolean(), $"{width}: the marker sits on its text line (scale {marker.GetProperty("scale")}): {marker}");
                Assert.IsTrue(Math.Abs(marker.GetProperty("markerTop").GetDouble() - marker.GetProperty("textTop").GetDouble()) <= 2 + marker.GetProperty("textBottom").GetDouble() - marker.GetProperty("textTop").GetDouble(), $"{width}: within a line of the text top: {marker}");
            }

            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A range selection in a bounded frame (the inspector docked, the mini toolbar up) paints no stray exact-primary vertical line: the page surface has no focus ring, no caret over a range and no narrow primary box in the document region. Phase 33: at the desktop width in light and in dark, and on a tablet (820, the inspector a sheet) in light and in dark")]
    public async Task BoundedFrame_RangeSelection_ShowsNoStrayPrimaryLine()
    {
        foreach (var (width, height, touch, dark) in new[] { (1920, 1000, false, false), (1920, 1000, false, true), (820, 1180, true, false), (820, 1180, true, true) })
        {
            await AssertNoStrayPrimaryLineAsync(width, height, touch, dark);
        }
    }

    private async Task AssertNoStrayPrimaryLineAsync(int width, int height, bool touch, bool dark)
    {
        var label = $"{width}/{(dark ? "dark" : "light")}";
        var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId=phase-22-canvas-performance&showToolbar=true&preferLocalDraft=false&height=viewport&pageFit=off", width, height, touch);
        if (dark)
        {
            await ApplyThemeAsync(page, dark: true, indigo: false);
        }

        if (width >= 1200)
        {
            // the docked inspector is part of the case at the desktop width; on a tablet it is a closed sheet (the range selection must not paint a line there either)
            await OpenInspectorTabAsync(page, "comments");
        }

        await page.WaitForTimeoutAsync(500);
        var point = await page.EvaluateAsync<int[]>("""
            () => {
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]').getBoundingClientRect();
                const node = Array.from(document.querySelectorAll('[data-canvas-text-rect]'))
                    .find(n => { const r = n.getBoundingClientRect(); return r.width > 60 && r.top > region.top + 40 && r.bottom < region.bottom - 40; });
                const r = node.getBoundingClientRect();
                return [Math.round(r.left + 12), Math.round(r.top + r.height / 2)];
            }
            """);
        await page.Mouse.DblClickAsync(point[0], point[1]);
        await Assertions.Expect(page.GetByTestId("document-mini-toolbar")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(800);

        var dom = await page.EvaluateAsync<string>("""
            () => {
                const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]').getBoundingClientRect();
                const stray = [];
                for (const el of document.querySelectorAll('.tm-document-editor *')) {
                    const r = el.getBoundingClientRect();
                    if (r.width < 0.5 || r.width > 4 || r.height < 40) continue;
                    if (r.left < region.left || r.right > region.right || r.top < region.top || r.bottom > region.bottom) continue;
                    const cs = getComputedStyle(el);
                    if (cs.visibility === 'hidden' || cs.display === 'none') continue;
                    if (cs.backgroundColor !== 'rgba(0, 0, 0, 0)' || parseFloat(cs.borderLeftWidth) > 0 || parseFloat(cs.borderRightWidth) > 0) {
                        stray.push((el.className?.baseVal ?? el.className ?? '').toString() + '|' + el.getAttribute('data-testid') + '|' + cs.backgroundColor);
                    }
                }
                const surface = document.querySelector('.tm-document-editor__page-surface');
                return JSON.stringify({ stray, surfaceOutline: surface ? getComputedStyle(surface).outlineStyle : 'none', carets: document.querySelectorAll('[data-testid="document-canvas-caret"]').length });
            }
            """);
        using var domDoc = JsonDocument.Parse(dom);
        Assert.AreEqual(0, domDoc.RootElement.GetProperty("stray").GetArrayLength(), $"{label}: no narrow tall painted box in the document region: {dom}");
        Assert.AreEqual("none", domDoc.RootElement.GetProperty("surfaceOutline").GetString(), $"{label}: the page surface has no focus ring in a bounded frame");
        Assert.AreEqual(0, domDoc.RootElement.GetProperty("carets").GetInt32(), $"{label}: a range selection shows no caret");

        // Pixels: no vertical run of the primary colour (resolved from the token at run time) (a 1-4 px line, 60 px or longer) inside the document region (the toolbar, header and inspector are outside it).
        var region = (await page.Locator("[data-region='doc'][data-scroll-viewport='true']").BoundingBoxAsync())!;
        async Task<string> ScanAsync()
        {
            var png = await page.ScreenshotAsync(new PageScreenshotOptions { Type = ScreenshotType.Png });
            return await page.EvaluateAsync<string>("""
            async (arg) => {
                const base64 = arg[0]; const x = Number(arg[1]), y = Number(arg[2]), w = Number(arg[3]), h = Number(arg[4]);
                if (![x, y, w, h].every(Number.isFinite)) return 'bad-args';
                const img = new Image();
                await new Promise((resolve, reject) => { img.onload = resolve; img.onerror = reject; img.src = 'data:image/png;base64,' + base64; });
                const canvas = document.createElement('canvas');
                canvas.width = img.width; canvas.height = img.height;
                const ctx = canvas.getContext('2d');
                ctx.drawImage(img, 0, 0);
                // the primary colour as the page paints it (a token, so it follows the theme and a host's brand): resolved through a probe element and a 1 px canvas
                const probe = document.createElement('div');
                probe.style.color = 'var(--tm-color-primary)';
                document.body.appendChild(probe);
                const resolved = getComputedStyle(probe).color;
                probe.remove();
                const swatch = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
                swatch.canvas.width = 1; swatch.canvas.height = 1;
                swatch.fillStyle = resolved;
                swatch.fillRect(0, 0, 1, 1);
                const [pr, pg, pb] = swatch.getImageData(0, 0, 1, 1).data;
                const scale = img.width / window.innerWidth;
                const data = ctx.getImageData(Math.round(x * scale), Math.round(y * scale), Math.round(w * scale), Math.round(h * scale));
                const hits = [];
                for (let col = 0; col < data.width; col++) {
                    let run = 0, best = 0;
                    for (let row = 0; row < data.height; row++) {
                        const i = (row * data.width + col) * 4;
                        const near = Math.abs(data.data[i] - pr) <= 6 && Math.abs(data.data[i + 1] - pg) <= 6 && Math.abs(data.data[i + 2] - pb) <= 6;
                        run = near ? run + 1 : 0;
                        best = Math.max(best, run);
                    }
                    if (best >= 60 * scale) hits.push([Math.round(x + col / scale), best]);
                }
                return JSON.stringify(hits);
            }
            """, new object[] { Convert.ToBase64String(png), (double)region.X, (double)region.Y, (double)region.Width, (double)region.Height });
        }

        var line = await ScanAsync();
        Assert.AreEqual("[]", line, $"{label}: no 60 px tall primary-colour line in the document region");

        // The scan is a real instrument: a 2 px exact-primary line painted into the region is found.
        await page.EvaluateAsync("""
            region => {
                const line = document.createElement('div');
                line.id = 'p25-probe-line';
                line.style.cssText = `position:fixed;left:${region[0] + 300}px;top:${region[1] + 40}px;width:2px;height:120px;background:var(--tm-color-primary);z-index:99999`;
                document.body.appendChild(line);
            }
            """, new double[] { region.X, region.Y });
        await page.WaitForTimeoutAsync(200);
        StringAssert.Contains(await ScanAsync(), "[[", $"{label}: the pixel scan sees a planted line");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The docked inspector's text tabs all lie inside their row for every active tab - no tab half hidden behind the edge fade, no sideways scroll")]
    public async Task DockedInspector_TextTabs_AreNeverClipped()
    {
        foreach (var width in new[] { 1600, 1920 })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", width, 900, false);
            foreach (var tab in new[] { "comments", "revisions", "versions", "properties" })
            {
                await OpenInspectorTabAsync(page, tab);
                await page.WaitForTimeoutAsync(300);
                var probe = await page.EvaluateAsync<JsonElement>("""
                    () => {
                        const list = document.querySelector('[data-testid="document-side-panel"] [role="tablist"]');
                        const lr = list.getBoundingClientRect();
                        return {
                            scrolls: list.scrollWidth > list.clientWidth + 1,
                            fade: list.getAttribute('data-overflow-start') === 'true' || list.getAttribute('data-overflow-end') === 'true',
                            outside: [...list.querySelectorAll('[role=tab]')].filter(t => { const r = t.getBoundingClientRect(); return r.left < lr.left - 1 || r.right > lr.right + 1; }).length,
                            tabs: list.querySelectorAll('[role=tab]').length,
                        };
                    }
                    """);
                Assert.IsTrue(probe.GetProperty("tabs").GetInt32() >= 4, $"{width}/{tab}: Properties, Comments, Revisions and Versions: {probe}");
                Assert.IsFalse(probe.GetProperty("scrolls").GetBoolean(), $"{width}/{tab}: the row does not scroll: {probe}");
                Assert.IsFalse(probe.GetProperty("fade").GetBoolean(), $"{width}/{tab}: no edge fade over a tab: {probe}");
                Assert.AreEqual(0, probe.GetProperty("outside").GetInt32(), $"{width}/{tab}: every tab inside the row: {probe}");
            }

            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The View tab: every control of the ribbon row is the topmost element at its centre (no sibling overlaps it) and is clicked for real, at 1440 and 1280")]
    public async Task ViewTab_ButtonsDoNotOverlap()
    {
        foreach (var width in new[] { 1440, 1280 })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", width, 900, false);
            await page.GetByTestId("document-ribbon-tab-view").ClickAsync();
            await page.WaitForTimeoutAsync(500);
            var probe = await page.EvaluateAsync<JsonElement>("""
                () => {
                    const bar = document.querySelector('[data-testid="document-ribbon-toolbar"]');
                    const hits = [];
                    const boxes = [];
                    for (const el of bar.querySelectorAll('button:not([disabled]), [role="button"], select, input')) {
                        const r = el.getBoundingClientRect();
                        if (r.width < 2 || r.height < 2 || getComputedStyle(el).visibility === 'hidden') continue;
                        boxes.push({ el, r });
                        const top = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                        if (!top || !(top === el || el.contains(top) || top.contains(el))) hits.push((el.getAttribute('data-testid') || el.textContent.trim().slice(0, 20)) + ' covered by ' + (top?.getAttribute?.('data-testid') || top?.className));
                    }
                    let overlaps = 0;
                    for (let i = 0; i < boxes.length; i++) for (let j = i + 1; j < boxes.length; j++) {
                        const a = boxes[i], b = boxes[j];
                        if (a.el.contains(b.el) || b.el.contains(a.el)) continue;
                        const w = Math.min(a.r.right, b.r.right) - Math.max(a.r.left, b.r.left), h = Math.min(a.r.bottom, b.r.bottom) - Math.max(a.r.top, b.r.top);
                        if (w > 1 && h > 1) overlaps++;
                    }
                    return { covered: hits, overlaps, controls: boxes.length };
                }
                """);
            Assert.IsTrue(probe.GetProperty("controls").GetInt32() >= 4, $"{width}: the View tab has controls: {probe}");
            Assert.AreEqual(0, probe.GetProperty("covered").GetArrayLength(), $"{width}: no control of the View tab is covered by a sibling: {probe}");
            Assert.AreEqual(0, probe.GetProperty("overlaps").GetInt32(), $"{width}: no two controls overlap: {probe}");
            await page.GetByTestId("document-zoom-page-width").ClickAsync();
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("The image card in three positions - image near the top of the window (below), with room above (above, first), and with the Image inspector open - at 1920 (docked inspector) and 1440 (an overlay sheet): it never lies on the ribbon, the image or the inspector")]
    public async Task ImageCard_InThreePositions_NeverCoversTheRibbonTheImageOrTheInspector()
    {
        foreach (var width in new[] { 1920, 1440 })
        {
            // "bottom": the first image lower in a taller window (its placement is only checked for overlap)
            foreach (var (name, offsetFromRibbon, inspector, height, imageIndex) in new[] { ("top", 60.0, false, 900, 0), ("bottom", 400.0, false, 1000, 0), ("inspector", 60.0, true, 900, 0) })
            {
                var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", width, height, false);
                await page.EvaluateAsync("idx => { window.__p25Pick = () => { const all = [...document.querySelectorAll('[data-canvas-object][data-object-id]')]; return all[Math.min(idx, all.length - 1)]; }; }", imageIndex);
                await page.EvaluateAsync("""
                    offset => {
                        const image = window.__p25Pick();
                        const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                        const r = image.getBoundingClientRect();
                        const wanted = offset >= 0 ? ribbon.bottom + offset : window.innerHeight - r.height - 24;
                        window.scrollBy(0, r.top - wanted);
                    }
                    """, offsetFromRibbon);
                await page.WaitForTimeoutAsync(500);
                var center = await page.EvaluateAsync<JsonElement>("""
                    () => {
                        const r = window.__p25Pick().getBoundingClientRect();
                        const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                        return { x: r.left + r.width / 2, y: Math.max(r.top, ribbon.bottom + 4) + Math.min(r.height, window.innerHeight - r.top) / 4 };
                    }
                    """);
                await page.Mouse.ClickAsync((float)center.GetProperty("x").GetDouble(), (float)center.GetProperty("y").GetDouble());
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 15_000);
                if (!inspector)
                {
                    // the card is the full toolbar only while no Image inspector is open: close the context inspector, the card re-reports its placement
                    await page.GetByTestId("document-side-panel-context-close").ClickAsync();
                    // on an overlay sheet (1440) "back" lands on the tabs: close the sheet itself so no inspector is open
                    if (await page.GetByTestId("document-side-panel-close").CountAsync() > 0)
                    {
                        await page.GetByTestId("document-side-panel-close").ClickAsync();
                    }
                }

                await page.WaitForTimeoutAsync(900);
                var probe = await page.EvaluateAsync<JsonElement>("""
                    () => {
                        const card = document.querySelector('[data-testid="document-mini-toolbar"][data-mini-toolbar-mode="object"]');
                        const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                        const i = window.__p25Pick().getBoundingClientRect();
                        const panelEl = document.querySelector('[data-region="inspector"] .tm-document-side-panel');
                        const panel = panelEl ? panelEl.getBoundingClientRect() : null;
                        if (!card) return { present: false };
                        const c = card.getBoundingClientRect();
                        const area = (a, b) => { const w = Math.min(a.right, b.right) - Math.max(a.left, b.left), h = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top); return w > 0 && h > 0 ? w * h : 0; };
                        return { present: true, placement: card.getAttribute('data-placement'), overlap: area(c, i), overSheet: panel && panel.width > 0 ? area(c, panel) : 0, aboveRibbon: c.top < ribbon.bottom - 0.5, inside: c.bottom <= window.innerHeight + 0.5 && c.top >= 0, top: c.top, ribbonBottom: ribbon.bottom };
                    }
                    """);
                var label = $"{width}/{name}";
                if (!probe.GetProperty("present").GetBoolean())
                {
                    // The card may give way entirely: with the inspector open and no room, or when an overlay inspector sheet leaves less room than its width.
                    Assert.IsTrue(inspector || width < 1920, $"{label}: the card may only be absent when the inspector is open or an overlay sheet took its room");
                }
                else
                {
                    var placement = probe.GetProperty("placement").GetString();
                    Assert.IsFalse(probe.GetProperty("aboveRibbon").GetBoolean(), $"{label}: the card never goes over the ribbon: {probe}");
                    Assert.IsTrue(probe.GetProperty("inside").GetBoolean(), $"{label}: inside the window: {probe}");
                    Assert.AreEqual(0, probe.GetProperty("overSheet").GetDouble(), 0.5, $"{label}: the card never lies over the inspector: {probe}");
                    if (placement != "overlap")
                    {
                        Assert.AreEqual(0, probe.GetProperty("overlap").GetDouble(), 0.5, $"{label}: the card does not cover the image ({placement}): {probe}");
                    }
                    else
                    {
                        Assert.IsFalse(inspector, $"{label}: with the inspector open the overlapping card gives way instead: {probe}");
                    }

                    // The room above the first image is about 240 px (the demo document puts it that far under the ribbon): too little for the full card (about 420 px, which then goes
                    // below or beside), enough for the one-row card of the open inspector - above-first for the big card is pinned by the node tests (mini-toolbar-clip.test.mjs).
                    if (name == "inspector" && width == 1920)
                    {
                        Assert.AreEqual("above", placement, $"{label}: with room above the one-row card goes ABOVE the image first: {probe}");
                    }
                }

                await page.Context.CloseAsync();
            }
        }
    }

    [TestMethod]
    [Description("The phone zoom pill is an APG menu (menuitemradio) on the keyboard: one tab stop, the arrows move the focus and wrap; 'Fit text column' picked twice does not stay armed for a later zoom")]
    public async Task ZoomPill_IsAnApgRadioGroup_AndFitTextColumnDoesNotStayArmed()
    {
        // The pill is opened over the scaled A4 page (phoneReading=fitpage, phase 31): Fit page is the checked entry; Reflow is the first of the four entries.
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}&phoneReading=fitpage", 390, 844, true);
        await page.GetByTestId("document-zoom-pill-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var tabStops = await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('[role=menuitemradio]')].filter(r => r.getAttribute('tabindex') === '0').map(r => r.getAttribute('data-testid'))");
        CollectionAssert.AreEqual(new[] { "document-zoom-pill-fit-page" }, tabStops, "one tab stop: the checked item");
        await WaitForPredicateAsync(page, "() => document.activeElement?.getAttribute('data-testid') === 'document-zoom-pill-fit-page'", 5_000);
        Assert.AreEqual("menu", await page.Locator(".tm-document-zoom-pill__menu").GetAttributeAsync("role"));

        // the arrows never scroll the page behind the popover (menu-keys.mjs cancels them)
        var scrollBefore = await page.EvaluateAsync<double>("() => window.scrollY");
        await page.Keyboard.PressAsync("ArrowDown");
        Assert.AreEqual("document-zoom-pill-fit-text", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid')"), "ArrowDown moves the focus to the next radio");
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowDown");
        Assert.AreEqual("document-zoom-pill-reflow", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid')"), "the arrows wrap over all four entries (Fit page -> Fit text column -> 100 % -> Reflow)");
        await page.Keyboard.PressAsync("ArrowUp");
        Assert.AreEqual("document-zoom-pill-100", await page.EvaluateAsync<string>("() => document.activeElement?.getAttribute('data-testid')"), "ArrowUp wraps backwards");
        await page.Keyboard.PressAsync("End");
        await page.Keyboard.PressAsync("Home");
        Assert.AreEqual(scrollBefore, await page.EvaluateAsync<double>("() => window.scrollY"), 0.5, "the arrows, Home and End did not scroll the page");

        // Fit text column twice (the second run ends at the same percent) ...
        await page.GetByTestId("document-zoom-pill-fit-text").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForTimeoutAsync(900);
        await page.GetByTestId("document-zoom-pill-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
        await page.GetByTestId("document-zoom-pill-fit-text").ClickAsync();
        await page.WaitForTimeoutAsync(900);
        // ... then another zoom from the engine (a pinch lands as a report): the entry is no longer the checked one.
        await page.EvaluateAsync("""
            async () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const module = await import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/interop.mjs');
                module.execCommand(host.getAttribute('data-canvas-engine-handle'), 'setZoom', JSON.stringify({ percent: 95 }));
            }
            """);
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-button")).ToContainTextAsync("95", new() { Timeout = 10_000 });
        await page.GetByTestId("document-zoom-pill-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-zoom-pill-fit-text")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual("false", await page.GetByTestId("document-zoom-pill-fit-text").GetAttributeAsync("aria-checked"), "the memory of 'Fit text column' ended with the first answer");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("The revision markers now lie over their text: a click, a double click and a drag on a tracked run still drive the canvas selection (caret, word, range) and a click on the marker selects the revision")]
    public async Task RevisedText_WithRevisionMarkersOverIt_StillTakesCaretWordAndDragSelection()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1440, 900, false);
        var marker = page.Locator("[data-testid='document-canvas-revision-marker'][data-revision-id='canvas-phase17-revision-insert']").First;
        await marker.ScrollIntoViewIfNeededAsync();
        await page.WaitForTimeoutAsync(300);
        var box = (await marker.BoundingBoxAsync())!;
        var y = box.Y + box.Height / 2;
        var rootState = "() => { const r = document.querySelector('[data-testid=\"document-canvas-engine-root\"]'); return JSON.stringify({ collapsed: r.getAttribute('data-canvas-selection-collapsed'), block: r.getAttribute('data-canvas-selection-focus-block-id'), anchor: r.getAttribute('data-canvas-selection-anchor-offset'), focus: r.getAttribute('data-canvas-selection-focus-offset') }); }";

        // a drag across the run is a RANGE selection (the marker does not swallow the pointer gesture)
        await page.Mouse.MoveAsync((float)(box.X + 2), (float)y);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync((float)(box.X + box.Width - 2), (float)y, new MouseMoveOptions { Steps = 8 });
        await page.Mouse.UpAsync();
        await page.WaitForTimeoutAsync(400);
        using (var drag = JsonDocument.Parse(await page.EvaluateAsync<string>(rootState)))
        {
            Assert.AreEqual("false", drag.RootElement.GetProperty("collapsed").GetString(), $"a drag over a tracked run selects a range: {drag.RootElement}");
        }

        // a double click selects the word under it
        await page.Mouse.DblClickAsync((float)(box.X + box.Width / 2), (float)y);
        await page.WaitForTimeoutAsync(400);
        using (var dbl = JsonDocument.Parse(await page.EvaluateAsync<string>(rootState)))
        {
            Assert.AreEqual("false", dbl.RootElement.GetProperty("collapsed").GetString(), $"a double click on a tracked run selects a word: {dbl.RootElement}");
        }

        // a single click is a plain click on the marker: the caret is collapsed (the press placed it) and the click selects the revision, which moves the caret to its anchor
        await page.Mouse.ClickAsync((float)(box.X + box.Width / 2), (float)y);
        await page.WaitForTimeoutAsync(400);
        using (var click = JsonDocument.Parse(await page.EvaluateAsync<string>(rootState)))
        {
            Assert.AreEqual("true", click.RootElement.GetProperty("collapsed").GetString(), $"a plain click leaves a caret, not a range: {click.RootElement}");
        }

        // and the marker still selects its revision
        Assert.AreEqual("canvas-phase17-revision-insert", await page.EvaluateAsync<string>("() => document.querySelector('[data-testid=\"document-canvas-revision-overlay\"]').getAttribute('data-canvas-revision-selected-id')"));
        await page.Context.CloseAsync();
    }
}
