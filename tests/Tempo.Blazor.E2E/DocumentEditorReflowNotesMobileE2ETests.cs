using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 50 (decision <c>DE-REFLOW-NOTES-RICH-INLINE</c>, builds on <c>DE-REFLOW-NOTES-BLOCK</c>): the notes of the phone's reading reflow on an emulated iPhone 13
/// (390 x 664 css px at a device scale of 3, a coarse touch pointer, a mobile user agent). Pins what a finger gets: the tap on a marker opens the sheet WITHOUT moving the keyboard focus into
/// an input, the touch area of a marker is at least 24 x 24 css px, the back link of the closing block puts the caret next to the reference, the sheet shows the formatting and the safe
/// hyperlink of the note (and renders a <c>javascript:</c> link as text), and a hyperlink of the closing block opens on a tap. The node tests (<c>reflow-notes.test.mjs</c>,
/// <c>interop-reflow.test.mjs</c>) pin the layout and the model; the bUnit tests pin the rendering. The real devices (iOS Safari, Android Chrome, VoiceOver, TalkBack) stay a manual task.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorReflowNotesMobileE2ETests : WasmTestBase
{
    private const string DocumentId = "phase-18-canvas-search-outline-toc";
    private const string FootnoteText = "See annex B at the docs or here";
    private const string EndnoteText = "Endnote: the parties signed the annex on the same day.";
    private const string IPhone13UserAgent = "Mozilla/5.0 (iPhone; CPU iPhone OS 15_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/15.0 Mobile/15E148 Safari/604.1";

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

    // The iPhone 13 profile of Playwright's device registry (the registry itself belongs to the WebKit leg; the shared browser here is Chromium, so the profile is spelled out).
    private static BrowserNewContextOptions IPhone13() => new()
    {
        ViewportSize = new ViewportSize { Width = 390, Height = 664 },
        ScreenSize = new ScreenSize { Width = 390, Height = 844 },
        DeviceScaleFactor = 3,
        IsMobile = true,
        HasTouch = true,
        UserAgent = IPhone13UserAgent,
        Locale = "en-US",
        IgnoreHTTPSErrors = true,
        ReducedMotion = ReducedMotion.Reduce,
    };

    private async Task<(IPage Page, List<string> Errors)> OpenAsync()
    {
        var context = await CreateContextAsync(IPhone13());
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("favicon", StringComparison.OrdinalIgnoreCase) && !message.Text.Contains("Failed to load resource", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"console: {message.Text}");
            }
        };

        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={DocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        await ApplyLightThemeAsync(page);
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-canvas-engine-root\"]')?.getAttribute('data-canvas-reflow') === 'true'", 20_000);
        await SettleAsync(page);
        return (page, errors);
    }

    private static Task SettleAsync(IPage page)
        => WaitForPredicateAsync(page, """
            () => {
                const root = document.querySelector('[data-testid="document-canvas-engine-root"]');
                const pageEl = document.querySelector('[data-testid="document-canvas-page"]');
                const key = root?.getAttribute('data-canvas-zoom-percent') + '|' + Math.round(pageEl?.getBoundingClientRect().width || 0);
                const now = performance.now();
                if (window.__p50Key !== key) { window.__p50Key = key; window.__p50At = now; }
                return now - window.__p50At > 600 && root?.getAttribute('data-canvas-layout-complete') === 'true';
            }
            """, 30_000);

    // One footnote (offset 10) and one endnote (offset 30) of the first long paragraph, through the engine's own commands, then the footnote body is replaced by a rich one: bold, a safe
    // https link and a javascript: link. Returns the block id of the paragraph.
    private static async Task<string> InsertNotesAsync(IPage page)
    {
        var blockId = await CanvasInteropBridge.EvaluateAsync<string>(page, "([footnote, endnote]) => {" + EnginePrelude +
            """
            const model = engine.modelStore.getModel();
            const blocks = [...(model.body?.blocks || []), ...(model.sections || []).flatMap(s => s.blocks || [])];
            const block = blocks.find(b => b.type === 'paragraph' && (b.content?.runs || [])[0]?.type === 'text' && (b.content.runs[0].text || '').length > 45);
            if (!block) { throw new Error('no long text paragraph'); }
            interop.execCommand(handle, 'insertEndnote', JSON.stringify({ blockId: block.id, offset: 30, text: endnote }));
            interop.execCommand(handle, 'insertFootnote', JSON.stringify({ blockId: block.id, offset: 10, text: footnote }));
            return block.id;
            }
            """, new[] { FootnoteText, EndnoteText });
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-canvas-a11y-note-count]')?.getAttribute('data-canvas-a11y-note-count') === '2'", 20_000);

        await CanvasInteropBridge.EvaluateAsync<bool>(page, "() => {" + EnginePrelude +
            """
            const model = JSON.parse(interop.getModelJson(handle));
            const note = model.notes.find(n => n.id.startsWith('footnote'));
            const run = (id, text, marks = []) => ({ id, type: 'text', text, marks });
            note.blocks[0].content.runs = [
                run('rn-a', 'See '),
                run('rn-b', 'annex B', [{ type: 'bold' }]),
                run('rn-c', ' at '),
                run('rn-d', 'the docs', [{ type: 'link', value: 'https://example.com/docs', link: { href: 'https://example.com/docs' } }]),
                run('rn-e', ' or '),
                run('rn-f', 'here', [{ type: 'link', value: 'javascript:alert(1)', link: { href: 'javascript:alert(1)' } }]),
            ];
            interop.replaceModel(handle, JSON.stringify(model));
            return true;
            }
            """);
        await WaitForPredicateAsync(page, """
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const engine = window.__tmCanvasInterop?.getEngineForTest(host?.getAttribute('data-canvas-engine-handle') || '');
                const targets = engine?.lastRender?.selectionLayout?.reflowNoteTargets || [];
                return targets.filter(t => t.role === 'reference').length === 2 && targets.filter(t => t.role === 'back').length === 2
                    && targets.filter(t => t.role === 'link').length >= 1 && engine.lastRender.layoutComplete !== false;
            }
            """, 30_000);
        await SettleAsync(page);
        return blockId;
    }

    // Scrolls the target (`role`, optionally of `noteId`) to the middle of the screen and returns where a finger lands (viewport px), once the page stopped moving.
    private static async Task<(double X, double Y)> ScrollToTargetAsync(IPage page, string role, string? noteId)
    {
        const string Locate = """
            ([role, noteId]) => {
            const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
            const engine = window.__tmCanvasInterop.getEngineForTest(host.getAttribute('data-canvas-engine-handle'));
            const target = engine.lastRender.selectionLayout.reflowNoteTargets.find(t => t.role === role && (!noteId || t.noteId === noteId));
            const pageEl = engine.canvasStack.pages.get(String(target.pageIndex)).pageElement;
            const scale = Number(pageEl.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
            const rect = pageEl.getBoundingClientRect();
            return [rect.left + (target.x + target.width / 2) * scale, rect.top + (target.y + target.height / 2) * scale];
            }
            """;
        var args = new[] { role, noteId ?? string.Empty };
        var first = await CanvasInteropBridge.EvaluateAsync<double[]>(page, Locate, args);
        await CanvasInteropBridge.EvaluateAsync<bool>(page, "delta => {" + EnginePrelude +
            " const scroller = engine.resolveReadingScroller(); if (scroller && !scroller.isDocument) { scroller.element.scrollTop += delta; } else { window.scrollBy({ top: delta, behavior: 'instant' }); } return true; }",
            first[1] - 664 * 0.45);
        await CanvasInteropBridge.WaitForFramesAsync(page, 30);
        var settled = await CanvasInteropBridge.EvaluateAsync<double[]>(page, Locate, args);
        Assert.IsTrue(settled[0] > 0 && settled[0] < 390 && settled[1] > 60 && settled[1] < 600, $"the {role} target is on the screen after the scroll: {string.Join(",", settled)}");
        return (settled[0], settled[1]);
    }

    private static async Task<string[]> NoteIdsAsync(IPage page)
        => await CanvasInteropBridge.EvaluateAsync<string[]>(page, "() => {" + EnginePrelude + " return engine.modelStore.getModel().notes.map(n => n.id); }");

    // ─── 1. a tap on the marker: the sheet, and no soft keyboard ─────────────

    [TestMethod]
    [Description("iPhone 13 emulation: a tap on a reference marker opens the sheet, the focus is NOT in an input / textarea / contenteditable (no soft keyboard), and the sheet shows bold and a safe https link")]
    public async Task IPhone13_TapOnTheMarker_OpensTheSheet_WithoutAKeyboard_AndShowsTheFormattingAndTheSafeLink()
    {
        var (page, errors) = await OpenAsync();
        await InsertNotesAsync(page);
        var footnoteId = (await NoteIdsAsync(page)).Single(id => id.StartsWith("footnote", StringComparison.Ordinal));
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => matchMedia('(pointer: coarse)').matches"), "the emulated device has a coarse pointer");
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => navigator.userAgent.includes('iPhone') && window.devicePixelRatio === 3"), "the iPhone 13 profile is in effect");

        var (x, y) = await ScrollToTargetAsync(page, "reference", footnoteId);
        await page.Touchscreen.TapAsync((float)x, (float)y);
        var panel = page.GetByTestId("document-note-popover");
        await Assertions.Expect(panel).ToBeVisibleAsync(new() { Timeout = 10_000 });
        Assert.IsTrue(await page.Locator(".tm-overlay-panel-sheet").CountAsync() >= 1, "on a phone the note is a bottom sheet");

        // the keyboard focus lands on the frame of the sheet, never on a text field (the hidden input of the canvas is an <input>: a tap on a marker must not focus it)
        await WaitForPredicateAsync(page, "() => { const p = document.querySelector('.tm-overlay-panel-sheet'); return !!p && p.contains(document.activeElement); }", 10_000);
        var active = await page.EvaluateAsync<JsonElement>(
            """
            () => {
                const e = document.activeElement;
                return { tag: e?.tagName, editable: !!e && (e.isContentEditable || e.matches('input, textarea, [contenteditable]:not([contenteditable="false"])')), testid: e?.getAttribute('data-testid') };
            }
            """);
        Assert.IsFalse(active.GetProperty("editable").GetBoolean(), $"no soft keyboard: the focus is on {active}");
        await CanvasInteropBridge.WaitForFramesAsync(page, 20);
        Assert.IsFalse(await page.EvaluateAsync<bool>("() => document.activeElement?.matches('input, textarea, [contenteditable]') === true"), "and it stays off every field");

        var text = page.GetByTestId("document-note-popover-text");
        await Assertions.Expect(text).ToHaveTextAsync(FootnoteText);
        await Assertions.Expect(text.Locator("strong")).ToHaveTextAsync("annex B");
        var anchor = text.Locator("a[href^=\"https:\"]");
        await Assertions.Expect(anchor).ToHaveCountAsync(1);
        await Assertions.Expect(anchor).ToHaveTextAsync("the docs");
        await Assertions.Expect(anchor).ToHaveAttributeAsync("href", "https://example.com/docs");
        await Assertions.Expect(anchor).ToHaveAttributeAsync("target", "_blank");
        await Assertions.Expect(anchor).ToHaveAttributeAsync("rel", "noopener noreferrer");

        // the javascript: link is text: no anchor, no javascript: href anywhere on the page
        Assert.AreEqual(1, await text.Locator("a").CountAsync(), "only the allow-listed link is an anchor");
        Assert.AreEqual(0, await page.Locator("a[href^='javascript' i]").CountAsync(), "no javascript: anchor reaches the DOM");
        StringAssert.Contains(await text.TextContentAsync() ?? string.Empty, "here");

        // the dialog is described by the container of all paragraphs
        var describedBy = await page.GetByTestId("document-note-popover").GetAttributeAsync("aria-describedby");
        Assert.AreEqual(await text.GetAttributeAsync("id"), describedBy);

        // the anchor opens through a real tap in a new context, never in the editor's page
        await page.EvaluateAsync("() => { window.__p50Opened = []; window.open = (...a) => { window.__p50Opened.push(a.slice(0, 2)); return null; }; document.addEventListener('click', e => { if (e.target.closest('a[target=\"_blank\"]')) { e.preventDefault(); window.__p50Opened.push(['anchor', e.target.closest('a').href]); } }, true); }");
        await anchor.TapAsync();
        await WaitForPredicateAsync(page, "() => window.__p50Opened.length >= 1", 5_000);
        Assert.AreEqual("anchor", await page.EvaluateAsync<string>("() => window.__p50Opened[0][0]"), "the tap went through the anchor of the sheet (not a window.open of the engine)");
        Assert.AreEqual("https://example.com/docs", await page.EvaluateAsync<string>("() => window.__p50Opened[0][1]"));

        Assert.AreEqual(0, errors.Count, "no console or page error: " + string.Join(" | ", errors));
        await page.Context.CloseAsync();
    }

    // ─── 2. the touch area ────────────────────────────────────────────────────

    [TestMethod]
    [Description("iPhone 13 emulation: the touch area of a reference marker and of a back link is at least 24 x 24 css px although the marker itself is a ~10 px superscript")]
    public async Task IPhone13_TheHitAreaOfAMarker_IsAtLeast24By24CssPixels()
    {
        var (page, errors) = await OpenAsync();
        await InsertNotesAsync(page);
        await WaitForPredicateAsync(page, "() => { window.__p50Notes ??= null; if (!window.__p50Notes && !window.__p50Loading) { window.__p50Loading = true; import('/_content/Tempo.Blazor.DocumentEditor/js/document-editor-canvas/layout/reflow-notes.mjs').then(m => { window.__p50Notes = m; }, () => { window.__p50Loading = false; }); } return !!window.__p50Notes; }", 30_000);

        var report = await CanvasInteropBridge.EvaluateAsync<JsonElement>(page, "() => {" + EnginePrelude +
            """
            const notes = window.__p50Notes;
            const targets = engine.lastRender.selectionLayout.reflowNoteTargets;
            const out = { minBox: notes.NOTE_TAP_MIN_BOX, items: [] };
            for (const role of ['reference', 'back']) {
                const target = targets.find(t => t.role === role);
                const pageEl = engine.canvasStack.pages.get(String(target.pageIndex)).pageElement;
                const scale = Number(pageEl.getAttribute('data-canvas-page-zoom-scale') || 1) || 1;
                const cx = target.x + target.width / 2;
                const cy = target.y + target.height / 2;
                // the CSS-px extent of the region that lands on the target, probed with no neighbouring text: the box the finger gets
                const extent = (axis) => {
                    let lo = 0, hi = 0;
                    for (let d = 0; d <= 60; d += 0.5) {
                        const hit = notes.findNoteTarget([target], target.pageIndex, axis === 'x' ? cx + d / scale : cx, axis === 'y' ? cy + d / scale : cy, { scale, textRects: [] });
                        if (hit) { hi = d; }
                    }
                    for (let d = 0; d <= 60; d += 0.5) {
                        const hit = notes.findNoteTarget([target], target.pageIndex, axis === 'x' ? cx - d / scale : cx, axis === 'y' ? cy - d / scale : cy, { scale, textRects: [] });
                        if (hit) { lo = d; }
                    }
                    return lo + hi;
                };
                out.items.push({ role, markerCssWidth: target.width * scale, markerCssHeight: target.height * scale, width: extent('x'), height: extent('y') });
            }
            return out;
            }
            """);
        Assert.IsTrue(report.GetProperty("minBox").GetDouble() >= 24, $"the engine promises at least 24 css px per axis: {report}");
        foreach (var item in report.GetProperty("items").EnumerateArray())
        {
            Assert.IsTrue(item.GetProperty("width").GetDouble() >= 24 && item.GetProperty("height").GetDouble() >= 24, $"the hit area of the {item.GetProperty("role")} is at least 24 x 24 css px: {item}");
        }

        var marker = report.GetProperty("items")[0];
        Assert.IsTrue(marker.GetProperty("markerCssWidth").GetDouble() < 24, $"the marker itself is smaller than the touch area (that is why the area exists): {marker}");
        Assert.AreEqual(0, errors.Count, "no console or page error: " + string.Join(" | ", errors));
        await page.Context.CloseAsync();
    }

    // ─── 3. the back link of the closing block ───────────────────────────────

    [TestMethod]
    [Description("iPhone 13 emulation: a tap on the back link of the closing block scrolls up and puts the caret right after the reference marker, without opening a note or a soft keyboard")]
    public async Task IPhone13_TapOnTheBackLink_PutsTheCaretNextToTheReference()
    {
        var (page, errors) = await OpenAsync();
        var blockId = await InsertNotesAsync(page);
        var footnoteId = (await NoteIdsAsync(page)).Single(id => id.StartsWith("footnote", StringComparison.Ordinal));

        var (x, y) = await ScrollToTargetAsync(page, "back", footnoteId);
        var scrollBefore = await ReadScrollAsync(page);
        await page.Touchscreen.TapAsync((float)x, (float)y);
        await WaitForPredicateAsync(page, "before => { const h = document.querySelector('[data-testid=\"document-canvas-engine-host\"]'); const e = window.__tmCanvasInterop.getEngineForTest(h.getAttribute('data-canvas-engine-handle')); const s = e.resolveReadingScroller(); return (s && !s.isDocument ? s.element.scrollTop : window.scrollY) < before - 40; }", scrollBefore, 10_000);

        // the caret state through the engine's own selection hook: the footnote was inserted at offset 10, its one-character marker ends at 11
        var resumed = await CanvasInteropBridge.EvaluateAsync<string>(page, "() => {" + EnginePrelude + " const f = engine.selectionController.getSelection().focus; return f.blockId + ':' + f.offset; }");
        Assert.AreEqual($"{blockId}:11", resumed, "the back link puts the caret after the marker the note was cited by");
        Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), "the back link opens no note");
        Assert.IsFalse(await page.EvaluateAsync<bool>("() => document.activeElement?.matches('input, textarea, [contenteditable]') === true"), "the caret moved without the soft keyboard");

        Assert.AreEqual(0, errors.Count, "no console or page error: " + string.Join(" | ", errors));
        await page.Context.CloseAsync();
    }

    // ─── 4. a hyperlink of the closing block ─────────────────────────────────

    [TestMethod]
    [Description("iPhone 13 emulation: a hyperlink inside a note of the closing block is underlined and opens on a tap (noopener); the javascript: link is not a target and is plain text on the canvas")]
    public async Task IPhone13_TapOnAHyperlinkOfTheClosingBlock_OpensItSafely()
    {
        var (page, errors) = await OpenAsync();
        await InsertNotesAsync(page);

        var targets = await CanvasInteropBridge.EvaluateAsync<JsonElement>(page, "() => {" + EnginePrelude +
            """
            const links = engine.lastRender.selectionLayout.reflowNoteTargets.filter(t => t.role === 'link');
            const runs = engine.lastRender.displayList.commands.filter(c => c.type === 'textRun' && String(c.blockId).startsWith('reflow-notes:'));
            const docs = runs.find(c => c.text.includes('docs'));
            const here = runs.find(c => c.text.includes('here'));
            return { hrefs: [...new Set(links.map(t => t.href))], docsUnderlined: !!docs && docs.style.decorations.includes('underline'), hereUnderlined: !!here && here.style.decorations.includes('underline') };
            }
            """);
        Assert.AreEqual("https://example.com/docs", string.Join(",", targets.GetProperty("hrefs").EnumerateArray().Select(e => e.GetString())), "only the safe link is a target");
        Assert.IsTrue(targets.GetProperty("docsUnderlined").GetBoolean(), "the link reads as a link on the canvas");
        Assert.IsFalse(targets.GetProperty("hereUnderlined").GetBoolean(), "the refused link is plain text");

        await page.EvaluateAsync("() => { window.__p50Opened = []; window.open = (...a) => { window.__p50Opened.push(a.slice(0, 3)); return null; }; }");
        var (x, y) = await ScrollToTargetAsync(page, "link", null);
        await page.Touchscreen.TapAsync((float)x, (float)y);
        await WaitForPredicateAsync(page, "() => window.__p50Opened.length >= 1", 10_000);
        Assert.AreEqual("https://example.com/docs", await page.EvaluateAsync<string>("() => window.__p50Opened[0][0]"));
        StringAssert.Contains(await page.EvaluateAsync<string>("() => String(window.__p50Opened[0][2])"), "noopener");
        Assert.AreEqual(0, await page.GetByTestId("document-note-popover").CountAsync(), "a link opens no note");
        Assert.IsFalse(await page.EvaluateAsync<bool>("() => document.activeElement?.matches('input, textarea, [contenteditable]') === true"), "and no soft keyboard");

        Assert.AreEqual(0, errors.Count, "no console or page error: " + string.Join(" | ", errors));
        await page.Context.CloseAsync();
    }

    private static Task<double> ReadScrollAsync(IPage page)
        => CanvasInteropBridge.EvaluateAsync<double>(page, "() => {" + EnginePrelude + " const s = engine.resolveReadingScroller(); return s && !s.isDocument ? s.element.scrollTop : window.scrollY; }");
}
