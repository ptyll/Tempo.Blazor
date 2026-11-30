using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 33 (UX leftovers): the mini toolbar / image card never intersects the inspector sheet (the clip rect excludes it), the Compare -> Redline flow
/// writes "Hello world." -> "Hello there." as a w:del / w:ins pair that reads back as both texts with the right spaces, the format-revision markers stay inside their text, and the
/// remnants of the phase 2 panels (dark native controls, chevron sections, whole tab labels, a single close button) hold. The 2 px primary line guard lives in
/// <see cref="DocumentEditorRedesignPhase25E2ETests"/> (now also at the tablet width and in dark). Writes no files; the screenshots are <see cref="DocumentEditorRedesignPhase33CaptureE2ETests"/>.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase33E2ETests : WasmTestBase
{
    private const string ImageDocumentId = "phase-15-canvas-images";
    private const string ContractDocumentId = "contract-demo";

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

    private const string SheetIntersectionProbe = """
        () => {
            const area = (a, b) => { const w = Math.min(a.right, b.right) - Math.max(a.left, b.left), h = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top); return w > 0 && h > 0 ? w * h : 0; };
            const sheet = [...document.querySelectorAll('[data-testid="document-side-panel"]')].find(el => el.checkVisibility && el.checkVisibility() && el.getBoundingClientRect().width > 0);
            const cards = [...document.querySelectorAll('[data-testid="document-mini-toolbar"]')].filter(el => el.checkVisibility && el.checkVisibility());
            const s = sheet ? sheet.getBoundingClientRect() : null;
            return JSON.stringify({ sheet: s && { left: s.left, right: s.right, top: s.top, bottom: s.bottom }, cards: cards.map(c => { const r = c.getBoundingClientRect(); return { mode: c.getAttribute('data-mini-toolbar-mode'), placement: c.getAttribute('data-placement'), left: r.left, right: r.right, top: r.top, bottom: r.bottom, overSheet: s ? area(r, s) : 0 }; }) });
        }
        """;

    [TestMethod]
    [Description("UX 1 closed by another mechanism: the clip rect excludes the inspector sheet, so the image card and the text mini toolbar never intersect it - on a tablet (820) and at 1440, with the image selected and with a word selected")]
    public async Task MiniToolbarAndImageCard_NeverIntersect_TheInspectorSheet()
    {
        var seen = 0;
        var textSeenAt1440 = 0;
        foreach (var (width, height, touch) in new[] { (820, 1180, true), (1440, 900, false) })
        {
            // the image card, with the Image inspector (a sheet at these widths) open
            var page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId={ImageDocumentId}&showToolbar=true&preferLocalDraft=false", width, height, touch);
            var center = await page.EvaluateAsync<JsonElement>("""
                () => {
                    const image = document.querySelector('[data-canvas-object][data-object-id]');
                    const ribbon = document.querySelector('.tm-document-editor__ribbon').getBoundingClientRect();
                    window.scrollBy(0, image.getBoundingClientRect().top - (ribbon.bottom + 60));
                    const r = image.getBoundingClientRect();
                    return { x: r.left + r.width / 2, y: Math.max(r.top, ribbon.bottom + 4) + Math.min(r.height, window.innerHeight - r.top) / 4 };
                }
                """);
            await page.WaitForTimeoutAsync(500);
            await page.Mouse.ClickAsync((float)center.GetProperty("x").GetDouble(), (float)center.GetProperty("y").GetDouble());
            try
            {
                await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') === 'image'", 6_000);
            }
            catch (TimeoutException)
            {
                // a tablet keeps the inspector a CLOSED sheet: open it by hand, the card has to stay clear of it
                await OpenInspectorTabAsync(page, "comments");
            }

            await page.WaitForTimeoutAsync(900);
            using (var doc = JsonDocument.Parse(await page.EvaluateAsync<string>(SheetIntersectionProbe)))
            {
                Assert.IsTrue(doc.RootElement.GetProperty("sheet").ValueKind == JsonValueKind.Object, $"{width}: an inspector sheet is open: {doc.RootElement}");
                foreach (var card in doc.RootElement.GetProperty("cards").EnumerateArray())
                {
                    seen++;
                    Assert.AreEqual(0, card.GetProperty("overSheet").GetDouble(), 0.5, $"{width}: the image card never lies over the inspector sheet: {card} / {doc.RootElement.GetProperty("sheet")}");
                }
            }

            await page.Context.CloseAsync();

            // the text mini toolbar, with the Comments sheet open: a word that is NOT under the sheet is selected
            page = await OpenAsync($"{BaseUrl}/canvas-engine-host?documentId=phase-22-canvas-performance&showToolbar=true&preferLocalDraft=false&height=viewport&pageFit=off", width, height, touch);
            await OpenInspectorTabAsync(page, "comments");
            await page.WaitForTimeoutAsync(700);
            var point = await page.EvaluateAsync<int[]?>("""
                () => {
                    const sheet = [...document.querySelectorAll('[data-testid="document-side-panel"]')].find(el => el.checkVisibility && el.checkVisibility() && el.getBoundingClientRect().width > 0);
                    const s = sheet ? sheet.getBoundingClientRect() : null;
                    const region = document.querySelector('[data-region="doc"][data-scroll-viewport="true"]').getBoundingClientRect();
                    const node = [...document.querySelectorAll('[data-canvas-text-rect]')].find(n => {
                        const r = n.getBoundingClientRect();
                        return r.width > 60 && r.top > region.top + 40 && r.bottom < region.bottom - 40 && (!s || r.left + 40 < s.left);
                    });
                    if (!node) return null;
                    const r = node.getBoundingClientRect();
                    return [Math.round(r.left + 14), Math.round(r.top + r.height / 2)];
                }
                """);
            Assert.IsNotNull(point, $"{width}: a word outside the sheet was found to select (a probe that picked nothing proves nothing)");
            await page.Mouse.DblClickAsync(point[0], point[1]);
            await page.WaitForTimeoutAsync(900);
            using (var doc = JsonDocument.Parse(await page.EvaluateAsync<string>(SheetIntersectionProbe)))
            {
                var reason = await page.Locator(".tm-document-editor").First.GetAttributeAsync("data-mini-toolbar-reason");
                var cards = doc.RootElement.GetProperty("cards").EnumerateArray().ToList();
                foreach (var card in cards)
                {
                    seen++;
                    if (width == 1440)
                    {
                        textSeenAt1440++;
                    }

                    Assert.AreEqual(0, card.GetProperty("overSheet").GetDouble(), 0.5, $"{width}: the text mini toolbar never lies over the sheet: {card} / {doc.RootElement.GetProperty("sheet")}");
                }

                if (cards.Count == 0)
                {
                    // hidden: the engine says WHY - the sheet left too little room, not a lost selection
                    Assert.AreEqual("canvas-selection-no-room", reason, $"{width}: the toolbar is hidden because the sheet leaves no room for it");
                }
                else
                {
                    Assert.AreEqual("canvas-selection-range", reason, $"{width}: a shown toolbar reports the range reason");
                }

                if (width == 820)
                {
                    Assert.AreEqual(0, cards.Count, "820: the 384 px sheet leaves the document region narrower than the 360 px toolbar plus its margins, so the toolbar is hidden");
                }
            }

            await page.Context.CloseAsync();
        }

        Assert.IsTrue(seen > 0, "at least one card was measured against a sheet (a probe that saw nothing proves nothing)");
        Assert.IsTrue(textSeenAt1440 > 0, "at 1440 the text mini toolbar IS shown beside the sheet and was measured against it (the hidden case at 820 is not the only one covered)");
    }

    [TestMethod]
    [Description("Compare two versions (Hello world. -> Hello there.) and export the redline: the DOCX carries a w:del and a w:ins, and reads back as BOTH texts with exactly the original spaces")]
    public async Task CompareTwoVersions_ExportsARedline_WithDelInsAndTheRightSpaces()
    {
        // 1600: a docked inspector (the 1440 viewport presents it as a closed sheet)
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false", 1600, 900, false);
        await ClickRibbonAsync(page, "document-ribbon-tab-view");
        await ClickRibbonAsync(page, "document-open-versions");
        await Assertions.Expect(page.GetByTestId("document-version-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });

        await TypeAtTheEndOfTheFirstLineAsync(page, " Hello world.", backspaces: 0, placeCaret: true);
        await SaveAsync(page);
        await CreateVersionAsync(page, "Hello world version");
        await TypeAtTheEndOfTheFirstLineAsync(page, "there.", backspaces: 6, placeCaret: false);
        await SaveAsync(page);
        await CreateVersionAsync(page, "Hello there version");

        await ClickRibbonAsync(page, "document-ribbon-tab-review");
        await ClickRibbonAsync(page, "document-compare-open");
        await Assertions.Expect(page.GetByTestId("document-compare-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        foreach (var (side, label) in new[] { ("base", "Hello world version"), ("target", "Hello there version") })
        {
            await page.GetByTestId($"document-compare-{side}-change").ClickAsync();
            await page.GetByTestId($"document-compare-{side}-source").SelectOptionAsync("Version");
            var select = page.GetByTestId($"document-compare-{side}-version");
            await Assertions.Expect(select).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var value = await select.EvaluateAsync<string>("(el, text) => [...el.options].find(o => o.textContent.includes(text))?.value ?? ''", label);
            Assert.IsFalse(string.IsNullOrEmpty(value), $"the {side} picker lists the version '{label}'");
            await select.SelectOptionAsync(value);
        }

        await page.GetByTestId("document-compare-run").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-compare-result")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(page.GetByTestId("document-compare-no-differences")).ToHaveCountAsync(0);

        var export = page.GetByTestId("document-compare-export-redline");
        await Assertions.Expect(export).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var download = await page.RunAndWaitForDownloadAsync(async () => await export.ClickAsync());
        var path = await download.PathAsync();
        Assert.IsFalse(string.IsNullOrWhiteSpace(path), "the redline DOCX downloads");

        XDocument xml;
        using (var archive = ZipFile.OpenRead(path!))
        using (var stream = archive.GetEntry("word/document.xml")!.Open())
        {
            xml = XDocument.Load(stream);
        }

        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var dels = xml.Descendants(w + "del").ToList();
        var inss = xml.Descendants(w + "ins").Where(i => i.Descendants(w + "t").Any(t => t.Value.Contains("there", StringComparison.Ordinal))).ToList();
        Assert.AreEqual(1, dels.Count(d => d.Value.Contains("world", StringComparison.Ordinal)), $"exactly one w:del carries the deleted word: {BodyExcerpt(xml)}");
        Assert.AreEqual(1, inss.Count, $"exactly one w:ins carries the inserted word: {BodyExcerpt(xml)}");
        var del = dels.Single(d => d.Value.Contains("world", StringComparison.Ordinal));
        var ins = inss.Single();

        // Word's own shape: the deleted text is w:delText (never w:t) and the surrounding spaces are preserved
        Assert.AreEqual("world", string.Concat(del.Descendants(w + "delText").Select(t => t.Value)).Trim(), "the deleted word is a w:delText");
        Assert.AreEqual(0, del.Descendants(w + "t").Count(), "no w:t under a w:del");
        Assert.AreEqual("there", string.Concat(ins.Descendants(w + "t").Select(t => t.Value)).Trim(), "the inserted word is a w:t");

        // "Hello" and the full stop are untouched text, outside the del / ins
        var paragraph = del.Ancestors(w + "p").First();
        var untouched = string.Concat(paragraph.Descendants().Where(e => e.Name == w + "t" && !e.Ancestors().Any(a => a.Name == w + "del" || a.Name == w + "ins")).Select(e => e.Value));
        StringAssert.Contains(untouched, "Hello", "Hello sits outside the del / ins");
        StringAssert.Contains(untouched, ".", "the full stop sits outside the del / ins");

        // Reading the redline as the OLD text (no insertions, deletions kept) and as the NEW text (no deletions) gives each text back, spaces included.
        string Read(bool includeDeleted, bool includeInserted)
            => string.Concat(paragraph.Descendants().Where(e => e.Name == w + "t" || e.Name == w + "delText")
                .Where(e => (includeDeleted || (e.Name != w + "delText" && !e.Ancestors(w + "del").Any())) && (includeInserted || !e.Ancestors(w + "ins").Any()))
                .Select(e => e.Value));

        StringAssert.Contains(Read(includeDeleted: false, includeInserted: true), " Hello there.", "the new reading keeps 'Hello' and 'there' apart and the full stop attached");
        StringAssert.Contains(Read(includeDeleted: true, includeInserted: false), " Hello world.", "the old reading keeps 'Hello' and 'world' apart and the full stop attached");
        await page.Context.CloseAsync();
    }

    /// <summary>
    /// Narrows the text column (margins 144 pt - the field's maximum - three columns, 72 pt apart: each column about 54 pt = 72 px wide, a word or two per line) so the two-word revisions of the demo
    /// document wrap, closes the panel and waits until at least one revision has two markers. A timeout names what the overlay held, not only that it timed out.
    /// </summary>
    internal static async Task NarrowTheTextColumnAsync(IPage page)
    {
        foreach (var side in new[] { "document-margin-left", "document-margin-right" })
        {
            await page.GetByTestId(side).FillAsync("144");
            await page.GetByTestId(side).PressAsync("Tab");
        }

        await page.GetByTestId("document-column-count").SelectOptionAsync("3");
        await page.GetByTestId("document-column-spacing").FillAsync("72");
        await page.GetByTestId("document-column-spacing").PressAsync("Tab");
        await page.GetByTestId("document-page-layout-done").ClickAsync();
        try
        {
            await WaitForPredicateAsync(page, """
                () => {
                    const counts = {};
                    for (const m of document.querySelectorAll('[data-testid="document-canvas-revision-marker"]')) counts[m.getAttribute('data-revision-id')] = (counts[m.getAttribute('data-revision-id')] || 0) + 1;
                    return Object.values(counts).some(n => n >= 2);
                }
                """, 20_000);
        }
        catch (TimeoutException)
        {
            var dump = await page.EvaluateAsync<string>("""
                () => JSON.stringify({
                    markers: [...document.querySelectorAll('[data-testid="document-canvas-revision-marker"]')].map(m => m.getAttribute('data-revision-id') + '#' + m.getAttribute('data-revision-segment') + ' ' + Math.round(m.getBoundingClientRect().top)),
                    lines: [...document.querySelectorAll('[data-canvas-text-rect]')].slice(0, 12).map(n => n.getAttribute('data-block-id') + ' ' + Math.round(n.getBoundingClientRect().top) + ' ' + Math.round(n.getBoundingClientRect().width)),
                    left: document.querySelector('[data-testid="document-margin-left"]')?.value
                })
                """);
            Assert.Fail("no revision wrapped onto a second line after the margins were narrowed: " + dump);
        }
    }

    private const string MarkerLineProbe = """
        () => {
            const out = [];
            for (const marker of document.querySelectorAll('[data-testid="document-canvas-revision-marker"]')) {
                const m = marker.getBoundingClientRect();
                const cy = m.top + m.height / 2;
                // the text rects of the SAME LINE of the marker's block: the ones whose vertical span holds the marker's centre
                const rects = [...document.querySelectorAll(`[data-canvas-text-rect][data-block-id="${marker.getAttribute('data-block-id')}"]`)]
                    .map(n => n.getBoundingClientRect()).filter(r => cy >= r.top - 2 && cy <= r.bottom + 2);
                out.push({ id: marker.getAttribute('data-revision-id'), segment: Number(marker.getAttribute('data-revision-segment')), tabindex: marker.getAttribute('tabindex'), left: m.left, right: m.right,
                    lineLeft: rects.length ? Math.min(...rects.map(r => r.left)) : null, lineRight: rects.length ? Math.max(...rects.map(r => r.right)) : null });
            }
            return JSON.stringify(out);
        }
        """;

    private static void AssertMarkersStayOnTheirLine(JsonElement markers, string label)
    {
        foreach (var marker in markers.EnumerateArray())
        {
            Assert.AreNotEqual(JsonValueKind.Null, marker.GetProperty("lineLeft").ValueKind, $"{label}: the marker sits on a line of its block's text: {marker}");
            Assert.IsTrue(marker.GetProperty("left").GetDouble() >= marker.GetProperty("lineLeft").GetDouble() - 2, $"{label}: the marker starts where its line's text starts: {marker}");
            Assert.IsTrue(marker.GetProperty("right").GetDouble() <= marker.GetProperty("lineRight").GetDouble() + 2, $"{label}: the marker ends where its line's text ends: {marker}");
            Assert.AreEqual("-1", marker.GetProperty("tabindex").GetString(), $"{label}: a marker in the aria-hidden overlay is not a tab stop: {marker}");
        }
    }

    [TestMethod]
    [Description("Revision markers stay inside the text of THEIR LINE (the same-line text rects), at every width, and are not tab stops")]
    public async Task RevisionMarkers_StayWithinTheirLine_AtEveryWidth()
    {
        foreach (var (width, height, touch) in new[] { (390, 844, true), (820, 1180, true), (1440, 900, false) })
        {
            var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", width, height, touch);
            var probe = await page.EvaluateAsync<string>(MarkerLineProbe);
            using var doc = JsonDocument.Parse(probe);
            Assert.IsTrue(doc.RootElement.GetArrayLength() >= 3, $"{width}: the pending revisions have markers: {probe}");
            AssertMarkersStayOnTheirLine(doc.RootElement, width.ToString());
            await page.Context.CloseAsync();
        }
    }

    [TestMethod]
    [Description("A revision that wraps onto a second line gets one marker per line (data-revision-segment 0..n), each over its own line's text: the page margins are narrowed so the three revisions of the demo wrap")]
    public async Task RevisionMarkers_OfAWrappedRevision_HaveOneSegmentPerLine()
    {
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false);
        await ClickRibbonAsync(page, "document-ribbon-tab-layout");
        await ClickRibbonAsync(page, "document-page-layout");
        await Assertions.Expect(page.GetByTestId("document-page-layout-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await NarrowTheTextColumnAsync(page);
        var probe = await page.EvaluateAsync<string>(MarkerLineProbe);
        using var doc = JsonDocument.Parse(probe);
        var markers = doc.RootElement.EnumerateArray().ToList();
        var wrapped = markers.GroupBy(m => m.GetProperty("id").GetString()).Where(g => g.Count() >= 2).ToList();
        Assert.IsTrue(wrapped.Count >= 1, $"at least one revision wrapped onto a second line: {probe}");
        foreach (var group in wrapped)
        {
            CollectionAssert.AreEqual(Enumerable.Range(0, group.Count()).ToList(), group.Select(m => m.GetProperty("segment").GetInt32()).OrderBy(n => n).ToList(), $"{group.Key}: segments are numbered 0..n");
        }

        AssertMarkersStayOnTheirLine(doc.RootElement, "wrapped");
        var counts = await page.EvaluateAsync<string>("() => JSON.stringify([document.querySelector('[data-testid=\"document-canvas-revision-overlay\"]').getAttribute('data-canvas-revision-marker-count'), document.querySelector('[data-testid=\"document-canvas-revision-overlay\"]').getAttribute('data-canvas-revision-count')])");
        using var countsDoc = JsonDocument.Parse(counts);
        Assert.IsTrue(int.Parse(countsDoc.RootElement[0].GetString()!) > int.Parse(countsDoc.RootElement[1].GetString()!), $"more markers than revisions when one wraps: {counts}");
        await page.Context.CloseAsync();
    }

    [TestMethod]
    [Description("Phase 2 remnants verified at run time: the table and cell panels draw dark native controls in dark, the image inspector's sections are chevron toggles, the version panel has exactly one close button, the inspector's tab labels are whole")]
    public async Task PanelRemnants_NativeControlsChevronsSingleCloseAndWholeTabs()
    {
        // table + cell panels in dark: every .tm-input carries color-scheme dark and a dark fill (a light UA control on a dark panel was the defect)
        var page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false);
        await ApplyThemeAsync(page, dark: true, indigo: false);
        var cell = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-table-cell][data-cell-id='contract-pricing-table-r1-item']");
        await page.Mouse.ClickAsync((float)cell.X, (float)cell.Y);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-selection-cell-id') === 'contract-pricing-table-r1-item'", 10_000);
        foreach (var (command, panel) in new[] { ("tableProperties", "document-table-properties-panel"), ("cellProperties", "document-cell-properties-panel") })
        {
            await DocumentEditorRedesignPhase2CaptureE2ETests.RunPaletteCommandAsync(page, command);
            await Assertions.Expect(page.GetByTestId(panel)).ToBeVisibleAsync(new() { Timeout = 10_000 });
            var controls = await page.GetByTestId(panel).EvaluateAsync<string>("""
                root => JSON.stringify([...root.querySelectorAll('input.tm-input, select.tm-input')].map(el => {
                    const cs = getComputedStyle(el);
                    const [r, g, b] = (cs.backgroundColor.match(/[\d.]+/g) || [255, 255, 255]).map(Number);
                    return { tag: el.tagName, scheme: cs.colorScheme, luminance: 0.2126 * r + 0.7152 * g + 0.0722 * b };
                }))
                """);
            using var doc = JsonDocument.Parse(controls);
            Assert.IsTrue(doc.RootElement.GetArrayLength() > 0, $"{command}: the panel has native controls: {controls}");
            foreach (var control in doc.RootElement.EnumerateArray())
            {
                StringAssert.Contains(control.GetProperty("scheme").GetString(), "dark", $"{command}: the native control follows the dark scheme: {control}");
                Assert.IsTrue(control.GetProperty("luminance").GetDouble() < 140, $"{command}: the control is not a white box on the dark panel: {control}");
            }
        }

        await page.Context.CloseAsync();

        // image inspector: the sections are chevron toggles
        page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", 1440, 900, false);
        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, "[data-canvas-object][data-object-id='contract-inline-image']");
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await Assertions.Expect(page.GetByTestId("document-image-inspector")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var sections = await page.GetByTestId("document-image-inspector").EvaluateAsync<string>("""
            root => JSON.stringify([...root.querySelectorAll('[data-testid^="document-image-inspector-section-"]')].map(section => {
                const toggle = section.querySelector('button[aria-expanded]') || (section.matches('button[aria-expanded]') ? section : null);
                return { id: section.getAttribute('data-testid'), toggle: !!toggle, chevron: !!toggle?.querySelector('svg, .tm-icon, [data-icon]') };
            }))
            """);
        using (var doc = JsonDocument.Parse(sections))
        {
            Assert.IsTrue(doc.RootElement.GetArrayLength() >= 4, $"the image inspector has its sections: {sections}");
            foreach (var section in doc.RootElement.EnumerateArray())
            {
                Assert.IsTrue(section.GetProperty("toggle").GetBoolean() && section.GetProperty("chevron").GetBoolean(), $"the section is a chevron toggle: {section}");
            }
        }

        await page.Context.CloseAsync();

        // version panel (docked): one close button in the whole inspector, its own is not rendered; tab labels whole at the docked width
        page = await OpenAsync($"{BaseUrl}/document-editor?bounded=false&documentId={RevisionsDocumentId}", 1600, 900, false);
        await OpenInspectorTabAsync(page, "versions");
        await Assertions.Expect(page.GetByTestId("document-version-panel")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.AreEqual(0, await page.GetByTestId("document-version-panel-close").CountAsync(), "the docked version panel renders no close of its own");
        Assert.AreEqual(1, await page.GetByTestId("document-side-panel-close").CountAsync(), "the side panel's close is the only one");
        foreach (var tab in new[] { "comments", "revisions", "versions", "properties" })
        {
            await OpenInspectorTabAsync(page, tab);
            await page.WaitForTimeoutAsync(250);
            var clipped = await page.EvaluateAsync<string>("""
                () => JSON.stringify([...document.querySelectorAll('[data-testid="document-side-panel"] [role="tab"]')].filter(t => t.scrollWidth > t.clientWidth + 1).map(t => t.textContent.trim()))
                """);
            Assert.AreEqual("[]", clipped, $"{tab}: no tab label is cut");
        }

        await page.Context.CloseAsync();
    }

    private static string BodyExcerpt(XDocument xml)
    {
        var body = xml.Descendants().FirstOrDefault(e => e.Name.LocalName == "body")?.ToString(SaveOptions.DisableFormatting) ?? xml.ToString(SaveOptions.DisableFormatting);
        return body.Length > 2500 ? body[..2500] : body;
    }

    /// <summary>Puts the caret at the end of the first text line (the heading) and types <paramref name="text"/> there; <paramref name="backspaces"/> characters are removed first.</summary>
    private static async Task TypeAtTheEndOfTheFirstLineAsync(IPage page, string text, int backspaces, bool placeCaret)
    {
        if (placeCaret)
        {
            var point = await page.EvaluateAsync<int[]>("""
                () => {
                    const nodes = [...document.querySelectorAll('[data-canvas-text-rect]')];
                    const node = nodes.find(n => n.getBoundingClientRect().width > 40) ?? nodes[0];
                    node.scrollIntoView({ block: 'center' });
                    const r = node.getBoundingClientRect();
                    return [Math.round(r.right - 2), Math.round(r.top + r.height / 2)];
                }
                """);
            await page.Mouse.ClickAsync(point[0], point[1]);
        }

        await page.EvaluateAsync("() => document.querySelector('[data-testid=\"document-canvas-hidden-input\"]')?.focus()");
        for (var i = 0; i < backspaces; i++)
        {
            await page.Keyboard.PressAsync("Backspace");
        }

        await page.Keyboard.TypeAsync(text);
        await WaitForPredicateAsync(page, $"() => (document.querySelector('[data-testid=\"document-canvas-a11y-mirror\"]')?.textContent ?? '').includes({JsonSerializer.Serialize(text)})", 15_000);
    }

    private static async Task SaveAsync(IPage page)
    {
        await page.GetByTestId("document-save").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-dirty-status")).ToHaveCountAsync(0, new() { Timeout = 15_000 });
    }

    private static async Task CreateVersionAsync(IPage page, string label)
    {
        await page.GetByTestId("document-version-create-open").ClickAsync();
        await Assertions.Expect(page.GetByTestId("document-version-dialog")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.GetByTestId("document-version-label").FillAsync(label);
        await page.GetByTestId("document-version-label").PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("document-version-dialog")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        await Assertions.Expect(DocumentEditorRedesignPhase7E2ETests.VersionEntry(page, label)).ToBeVisibleAsync(new() { Timeout = 15_000 });
    }
}
